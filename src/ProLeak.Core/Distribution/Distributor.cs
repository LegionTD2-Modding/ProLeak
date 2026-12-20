using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using ProLeak.Core.Manifest;
using ProLeak.Core.Text;
using ProLeak.Core.Versioning;

namespace ProLeak.Core.Distribution;

/// <summary>Downloads URLs. Each <c>done</c> runs on the main thread.</summary>
public interface IFetch
{
    /// <summary>Downloads <paramref name="url"/>: <paramref name="done"/> gets the bytes or an error.</summary>
    void Fetch(string url, long maxBytes, Action<byte[]?, string?> done);

    /// <summary>
    /// Downloads <paramref name="url"/>, sending <paramref name="etag"/> (the ETag of a copy held,
    /// or null) as <c>If-None-Match</c>. A server that finds the copy current answers 304 without
    /// a body. With an ETag the wait is shorter than <see cref="Fetch"/>'s, since the held copy
    /// stands in on a failure.
    /// </summary>
    void FetchIfChanged(string url, long maxBytes, string? etag, Action<Fetched> done);

    /// <summary>
    /// Asks for <paramref name="url"/> without following its redirect: <paramref name="done"/>
    /// gets the absolute address it redirects to, or an error (an HTTP error status, or an answer
    /// that does not redirect). The wait is as short as <see cref="FetchIfChanged"/>'s.
    /// </summary>
    void Locate(string url, Action<string?, string?> done);
}

/// <summary>The answer to <see cref="IFetch.FetchIfChanged"/>.</summary>
public sealed class Fetched
{
    public Fetched(byte[]? data, string? etag, bool unchanged, string? error)
    {
        Data = data;
        ETag = etag;
        Unchanged = unchanged;
        Error = error;
    }

    /// <summary>The body of a 200 answer, else null.</summary>
    public byte[]? Data { get; }

    /// <summary>The ETag of a 200 answer, when the server sent one.</summary>
    public string? ETag { get; }

    /// <summary>True for a 304 answer: the held copy is current.</summary>
    public bool Unchanged { get; }

    /// <summary>Why the download failed, else null.</summary>
    public string? Error { get; }
}

/// <summary>
/// Runs file and hashing work away from the main thread. <paramref name="done"/> runs on the main
/// thread with the result. <c>work</c> must not touch state the main thread uses.
/// </summary>
public interface IWorker
{
    void Run<T>(Func<T> work, Action<T> done);
}

/// <summary>Swaps a plugin's files while it is unloaded and reports whether the new files loaded.</summary>
public interface IPluginHost
{
    /// <summary>
    /// Unloads plugin <paramref name="id"/> if loaded, runs <paramref name="swap"/>, loads it.
    /// When it does not load, unloads it, runs <paramref name="rollback"/>, loads the old files
    /// again and calls <paramref name="done"/> with the reason; otherwise with null.
    /// </summary>
    void Replace(string id, Action swap, Action rollback, Action<string?> done);

    /// <summary>
    /// Unloads plugin <paramref name="id"/> (and what depends on it), runs <paramref name="delete"/>
    /// and forgets it; calls <paramref name="done"/> with why the files could not go, or null.
    /// </summary>
    void Remove(string id, Action delete, Action<string?> done);
}

public sealed class DistributorOptions
{
    /// <summary>The game folder: the parent of <c>BepInEx</c> and <c>ProLeak</c>.</summary>
    public string GameRoot { get; set; } = "";
    public SemVer CoreVersion { get; set; }
    /// <summary>The GitHub repo ProLeak's own releases come from.</summary>
    public string CoreRepo { get; set; } = "";
    public string AuthorityUrl { get; set; } = "";
    /// <summary>Accepts <c>file://</c> URLs (dev mode only).</summary>
    public bool AllowFile { get; set; }
    /// <summary>A local folder of <c>&lt;owner&gt;/&lt;name&gt;/release.json</c> files read instead of GitHub (dev mode only).</summary>
    public string? ReleasesOverride { get; set; }
    /// <summary>The keys a ProLeak release's <c>SHA256SUMS.sig</c> must come from.</summary>
    public IReadOnlyList<ReleaseKey> TrustedKeys { get; set; } = Array.Empty<ReleaseKey>();
    public Func<DateTime> Clock { get; set; } = () => DateTime.UtcNow;
    public Action<string> Log { get; set; } = _ => { };

    /// <summary>
    /// Whether each check for updates (<see cref="Distributor.Start"/>, <see cref="Distributor.Recheck"/>)
    /// applies them itself: ProLeak first, then each installed registry plugin whose approved
    /// update fits the running ProLeak.
    /// </summary>
    public bool ApplyUpdates { get; set; } = true;

    /// <summary>
    /// Whether developer mode is on, read each time: it lets a plugin folder be imported
    /// (<see cref="Distributor.Import"/>) and checks the imported plugins for newer GitHub releases.
    /// </summary>
    public Func<bool> Dev { get; set; } = () => false;
}

/// <summary>
/// Finds, installs and updates registry plugins and ProLeak itself, and in developer mode imports
/// plugin folders and offers their newer GitHub releases. Every method runs on the main thread;
/// network answers arrive there through <see cref="IFetch"/>.
/// </summary>
public sealed class Distributor
{
    public const long MaxCoreBytes = 64L * 1024 * 1024;
    private const long MaxTextBytes = 1024 * 1024;
    private static readonly TimeSpan RetryFailedAfter = TimeSpan.FromMinutes(1);
    // The shortest time between two checks for updates.
    private static readonly TimeSpan RecheckAfter = TimeSpan.FromMinutes(1);
    // A saved answer that no check used for this long leaves the cache.
    private static readonly TimeSpan KeepUnused = TimeSpan.FromDays(30);

    private sealed class Lookup
    {
        // The approved version whose plugin.yml was read; null when it could not be.
        public RegistryVersion? Version;
        public string? Reason;
        public DateTime At;
        // From the approved commit's plugin.yml: its name and author, and its icon once downloaded.
        public PluginManifest? Manifest;
        public string? IconPath;
    }

    // A lookup that read its plugin.yml holds until the next check looks again; one that did not, for a minute.
    private bool Current(Lookup look) => look.Version != null || _opt.Clock() - look.At < RetryFailedAfter;

    private sealed class Installed
    {
        public SemVer? Version;
        public PluginSource? Source;
        // The plugin.yml's update.github, which a developer-mode import is checked against.
        public string? Github;
    }

    private bool IsDev(string id) => _installed.TryGetValue(id, out var inst) && inst.Source?.Dev == true;

    private readonly DistributorOptions _opt;
    private readonly IFetch _fetch;
    private readonly IPluginHost _host;
    private readonly IWorker _worker;
    private readonly PluginFolders _folders;
    // A saved answer: when a check last used it, its body and its ETag.
    private sealed class Saved
    {
        public DateTime At;
        public string Body = "";
        public string? ETag;
    }

    private readonly string _cachePath;
    private Dictionary<string, Saved>? _cache;
    // The 200 answers not yet parsed, with their ETags: Remember saves an answer once its caller accepts it.
    private readonly Dictionary<string, (string Body, string? ETag)> _fetched = new(StringComparer.Ordinal);
    private bool _started;
    private DateTime _checkedAt;

    private IReadOnlyList<RegistryEntry>? _entries;
    private string? _registryError;
    private bool _checking;
    private bool _coreChecking;
    private string? _coreCheckError;
    private readonly Dictionary<string, Lookup> _lookups = new(StringComparer.Ordinal);
    private readonly HashSet<string> _looking = new(StringComparer.Ordinal);
    private readonly HashSet<string> _busy = new(StringComparer.Ordinal);
    private readonly Dictionary<string, string> _errors = new(StringComparer.Ordinal);
    // Developer-mode imports: the newer GitHub release each offers, or why its lookup failed.
    private readonly Dictionary<string, Release> _devReleases = new(StringComparer.Ordinal);
    private readonly Dictionary<string, string> _devCheckErrors = new(StringComparer.Ordinal);
    // When each import was last looked up, and whether that answered: an answer holds until the
    // next check, a failure for a minute. The Mods menu asks on every redraw.
    private readonly Dictionary<string, (DateTime At, bool Answered)> _devLooked = new(StringComparer.Ordinal);
    private readonly HashSet<string> _devLooking = new(StringComparer.Ordinal);
    private Dictionary<string, Installed> _installed = new(StringComparer.Ordinal);

    private Release? _coreRelease;
    // Whether this check applied its updates.
    private bool _updatesDone;
    private string _coreState = "idle";
    private string? _coreError;

    public Distributor(DistributorOptions options, IFetch fetch, IPluginHost host, IWorker worker)
    {
        _opt = options;
        _fetch = fetch;
        _host = host;
        _worker = worker;
        _folders = new PluginFolders(Path.Combine(options.GameRoot, "ProLeak"));
        _cachePath = Path.Combine(options.GameRoot, "ProLeak", "cache", "registry.json");
    }

    /// <summary>
    /// Main thread. True once a ProLeak update is installed: it runs after the game restarts,
    /// which only then may be asked for.
    /// </summary>
    public bool RestartPending => _coreState == "restart";

    /// <summary>Raised on the main thread when an update was applied (a plugin, or ProLeak for the next launch).</summary>
    public event Action<UpdateNotice>? Updated;

    /// <summary>Raised on the main thread whenever <see cref="StatusJson"/> would change.</summary>
    public event Action? Changed;

    /// <summary>Raised on the main thread once the donors file is read (the authority file links to it).</summary>
    public event Action<IReadOnlyList<Donor>>? DonorsRead;

    /// <summary>Main thread. The donors, once their file is read; empty until then.</summary>
    public IReadOnlyList<Donor> Donors { get; private set; } = Array.Empty<Donor>();

    public static string ReleaseUrl(string repo, string? releasesOverride = null) =>
        releasesOverride == null ? $"https://api.github.com/repos/{repo}/releases/latest" : FileUrl(releasesOverride, repo, "release.json");

    /// <summary>
    /// The web page of a repo's latest release. It redirects to the release's tag outside the
    /// API's rate limit: to <c>.../releases/tag/&lt;tag&gt;</c>, or to <c>.../releases</c> when
    /// the repo has no release.
    /// </summary>
    public static string LatestPageUrl(string repo) => $"https://github.com/{repo}/releases/latest";

    /// <summary>A registry plugin's plugin.yml at an approved commit.</summary>
    public static string ManifestUrl(string repo, string commit, string? releasesOverride = null) =>
        releasesOverride == null ? $"https://raw.githubusercontent.com/{repo}/{commit}/plugin.yml" : FileUrl(releasesOverride, repo, commit + "/plugin.yml");

    /// <summary>A registry plugin's source archive at an approved commit.</summary>
    public static string ArchiveUrl(string repo, string commit, string? releasesOverride = null) =>
        releasesOverride == null ? $"https://codeload.github.com/{repo}/zip/{commit}" : FileUrl(releasesOverride, repo, commit + ".zip");

    /// <summary>Where a plugin's icon is read from: the file at its approved commit.</summary>
    public static string IconUrl(string repo, string commit, string icon, string? releasesOverride = null) =>
        releasesOverride == null ? $"https://raw.githubusercontent.com/{repo}/{commit}/{icon}" : FileUrl(releasesOverride, repo, commit + "/" + icon);

    private static string FileUrl(string folder, string repo, string file)
    {
        var path = folder.Replace('\\', '/').TrimEnd('/');
        if (!path.StartsWith("/", StringComparison.Ordinal)) { path = "/" + path; }
        return $"file://{path}/{repo}/{file}";
    }

    /// <summary>
    /// Main thread. Whether the startup checks still wait for an answer: the registry, ProLeak's
    /// latest release and the latest releases of the installed registry plugins.
    /// </summary>
    public bool Checking => _checking || _coreChecking || _donorsChecking || _looking.Count > 0;

    private bool _donorsChecking;
    private string? _donorsError;

    /// <summary>
    /// Main thread. Why each startup check that failed did: the registry, ProLeak's release, an
    /// installed registry plugin's release. Empty when they all answered.
    /// </summary>
    public IReadOnlyList<string> CheckFailures
    {
        get
        {
            var failures = new List<string>();
            if (_registryError != null) { failures.Add(_registryError); }
            if (_coreCheckError != null) { failures.Add(_coreCheckError); }
            if (_donorsError != null) { failures.Add(_donorsError); }
            foreach (var kv in _lookups.Where(kv => FromRegistry(kv.Key) && kv.Value.Version == null && kv.Value.Reason != null))
            {
                failures.Add($"{kv.Key}: {kv.Value.Reason}");
            }
            return failures;
        }
    }

    /// <summary>Reads the registry and checks installed registry plugins and ProLeak for newer releases.</summary>
    public void Start()
    {
        _started = true;
        Check();
    }

    /// <summary>
    /// Main thread. Checks again, as <see cref="Start"/> does (the game asks when its main menu
    /// opens). Skipped before <see cref="Start"/>, while a check runs, and within a minute of the
    /// last check. A check asks GitHub whether each saved answer changed; only a release tag that
    /// no saved answer has costs a request against GitHub's API rate limit.
    /// </summary>
    public void Recheck()
    {
        if (!_started || Checking || _opt.Clock() - _checkedAt < RecheckAfter) { return; }
        Check();
    }

    /// <summary>
    /// Main thread. Checks only ProLeak's own latest release and installs a newer one, as
    /// <see cref="Start"/> does, for a ProLeak that failed to start: a game update that broke it
    /// usually comes with a ProLeak release that runs on the new game. It leaves the registry, the
    /// plugins and the donors alone, and <see cref="Recheck"/> does nothing.
    /// </summary>
    public void StartCoreOnly()
    {
        _checkedAt = _opt.Clock();
        CheckCore();
    }

    private void Check()
    {
        _checkedAt = _opt.Clock();
        _updatesDone = false;
        _devLooked.Clear();
        LookDev();
        Rescan();
        _checking = true;
        // ProLeak's own check counts from now, so plugin updates at start wait for it.
        _coreChecking = true;
        Raise();
        Get(_opt.AuthorityUrl, true, MaxTextBytes, (text, error) =>
        {
            if (text == null) { RegistryFailed($"the plugin registry could not be reached ({error})"); return; }
            var (url, donors, bad) = Authority.Parse(text, _opt.AllowFile);
            if (url == null) { RegistryFailed($"the plugin registry is invalid: {bad}"); return; }
            Remember(_opt.AuthorityUrl, text);
            if (donors != null) { ReadDonors(donors); }
            Get(url, true, MaxTextBytes, (regText, regError) =>
            {
                if (regText == null) { RegistryFailed($"the plugin registry could not be reached ({regError})"); return; }
                var (entries, regBad) = Registry.Parse(regText);
                if (regBad != null) { RegistryFailed($"the plugin registry is invalid: {regBad}"); return; }
                Remember(url, regText);
                _entries = entries;
                _registryError = null;
                _opt.Log($"plugin registry: {entries.Count} plugins");
                // The check runs until every lookup has begun: one answered from the cache at
                // once must not apply the updates before the others are known.
                foreach (var e in entries.Where(e => FromRegistry(e.Id))) { Look(e); }
                _checking = false;
                Raise();
                UpdateWhenReady();
            });
        });
        CheckCore();
    }

    // The donors file: who gave to ProLeak. One that cannot be read leaves the name cards plain,
    // and the startup checks say so.
    private void ReadDonors(string url)
    {
        _donorsChecking = true;
        Get(url, true, MaxTextBytes, (text, error) =>
        {
            _donorsChecking = false;
            if (text == null)
            {
                DonorsFailed($"the donors file could not be read ({error})");
                return;
            }
            var (donors, skipped, bad) = Distribution.Donors.Parse(text);
            if (bad != null)
            {
                DonorsFailed($"the donors file is invalid: {bad}");
                return;
            }
            _donorsError = null;
            Remember(url, text);
            foreach (var why in skipped) { _opt.Log("donors: " + why); }
            Donors = donors;
            _opt.Log($"donors: {donors.Count}");
            DonorsRead?.Invoke(donors);
            Raise();
        });
    }

    private void DonorsFailed(string message)
    {
        _donorsError = message;
        _opt.Log(message);
        Raise();
    }

    /// <summary>Looks up the latest release of every registry plugin without a current lookup, and of every developer-mode import.</summary>
    public void Browse()
    {
        LookDev();
        if (_entries == null) { return; }
        foreach (var e in _entries.Where(e => !_lookups.TryGetValue(e.Id, out var look) || !Current(look))) { Look(e); }
    }

    /// <summary>
    /// Developer mode: copies the plugin in <paramref name="folder"/> (one holding a plugin.yml)
    /// into <c>plugins/&lt;id&gt;</c> and loads it, in place of an earlier import of the same
    /// plugin. Null when started, else why it cannot be; <paramref name="finished"/> then gets
    /// null once it loaded, or why it did not.
    /// </summary>
    public string? Import(string folder, Action<string?>? finished = null)
    {
        if (!_opt.Dev()) { return "developer mode is off"; }
        if (DevPlugins.Refused(folder, _opt.GameRoot) is { } refused) { return refused; }
        var ymlPath = Path.Combine(folder, "plugin.yml");
        if (!File.Exists(ymlPath)) { return "the folder has no plugin.yml"; }
        string yml;
        try { yml = File.ReadAllText(ymlPath); }
        catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { return "plugin.yml could not be read: " + e.Message; }
        var id = ManifestParser.DeclaredId(yml) ?? "";
        var parsed = ManifestParser.Parse(yml, id);
        if (parsed.Manifest is not { } manifest) { return "plugin.yml: " + string.Join("; ", parsed.Errors.Select(e => e.ToString())); }
        if (!manifest.RunsOn(_opt.CoreVersion)) { return $"{id} needs ProLeak {manifest.CoreRange}"; }
        Rescan();
        if (_installed.TryGetValue(id, out var inst) && inst.Source?.Dev != true)
        {
            return $"a plugin with the id {id} is already installed" + (inst.Source == null ? " by hand" : " from the registry");
        }
        if (_busy.Contains(id)) { return $"busy: {id} is being installed"; }
        _busy.Add(id);
        _errors.Remove(id);
        Raise();
        var folders = _folders;
        var now = _opt.Clock();
        Off(() =>
        {
            var staging = folders.PrepareStaging(id);
            var (skipped, error) = DevPlugins.Copy(folder, staging);
            if (error != null)
            {
                PluginFolders.DeleteDir(staging);
                return error;
            }
            PluginFolders.WriteDevSource(staging, folder, now);
            return skipped.Count > 0 ? "skipped:" + string.Join(", ", skipped) : null;
        }, error =>
        {
            if (error != null && !error.StartsWith("skipped:", StringComparison.Ordinal))
            {
                PluginFailed(id, error);
                finished?.Invoke(error);
                return;
            }
            if (error != null) { _opt.Log($"{id}: left out files a plugin may not contain: {error.Substring("skipped:".Length)}"); }
            SwapDev(id, $"imported {id} {manifest.Version} from {folder}", finished);
        });
        return null;
    }

    /// <summary>Installs (or updates) a registry plugin. Null when started, else why it cannot be.</summary>
    public string? Install(string id) => Begin(id, mustBeInstalled: false);

    /// <summary>The registry's approved version of a plugin, once a check read it; null otherwise.</summary>
    public string? ApprovedVersion(string id) => _lookups.TryGetValue(id, out var look) ? look.Version?.Version.ToString() : null;

    /// <summary>Whether the registry approves a plugin; null while that is not known (no check read the registry or the plugin's plugin.yml yet).</summary>
    public bool? Approves(string id) =>
        _entries == null ? null : _entries.All(e => e.Id != id) ? false : ApprovedVersion(id) != null ? true : null;

    /// <summary>The copy on this computer is the registry's approved one: from its repo, at its commit, and able to run on this ProLeak.</summary>
    public bool HoldsApproved(string id)
    {
        Rescan();
        if (!FromRegistry(id) || IsDev(id) || _busy.Contains(id)) { return false; }
        var latest = _entries!.First(e => e.Id == id).Latest;
        return string.Equals(_installed[id].Source!.Commit, latest.Commit, StringComparison.OrdinalIgnoreCase)
            && _lookups.TryGetValue(id, out var look) && look.Version is { } version && version.Equals(latest) && look.Reason == null;
    }

    /// <summary>Main thread. Looks up one registry plugin without a current lookup, and the registry itself when no check could read it.</summary>
    public void LookUp(string id)
    {
        if (_entries == null)
        {
            Recheck();
            return;
        }
        foreach (var e in _entries.Where(e => e.Id == id && (!_lookups.TryGetValue(id, out var look) || !Current(look)))) { Look(e); }
    }

    /// <summary>The name of the plugin the registry approves, as its manifest gives it; null when unknown.</summary>
    public string? ApprovedName(string id) => _lookups.TryGetValue(id, out var look) ? look.Manifest?.Name : null;

    /// <summary>The plugin is a developer-mode import, which the registry never replaces.</summary>
    public bool DevCopy(string id) => IsDev(id);

    /// <summary>An install, update or removal of the plugin is under way.</summary>
    public bool Installing(string id) => _busy.Contains(id);

    /// <summary>Why the plugin's last install, update or removal failed; null when it did not.</summary>
    public string? InstallError(string id) => _errors.TryGetValue(id, out var error) ? error : null;

    /// <summary>
    /// Updates an installed registry plugin, or a developer-mode import to its newer GitHub
    /// release. Null when started, else why it cannot be.
    /// </summary>
    public string? Update(string id)
    {
        Rescan();
        return IsDev(id) ? UpdateDev(id) : Begin(id, mustBeInstalled: true);
    }

    // A developer-mode import's newer release: its source archive, whose plugin.yml must have the
    // plugin's id and the release's version.
    private string? UpdateDev(string id)
    {
        if (!_opt.Dev()) { return "developer mode is off"; }
        if (_busy.Contains(id)) { return $"busy: {id} is already being updated"; }
        if (!_devReleases.TryGetValue(id, out var release)) { return $"no newer release of {id}"; }
        _busy.Add(id);
        _errors.Remove(id);
        Raise();
        _fetch.Fetch(release.ZipballUrl, Archive.MaxBytes, (zip, zipError) =>
        {
            if (zip == null) { PluginFailed(id, $"download failed ({zipError})"); return; }
            var folders = _folders;
            var core = _opt.CoreVersion;
            var now = _opt.Clock();
            Off(() => UnpackDev(folders, id, release, zip, core, now), error =>
            {
                if (error != null) { PluginFailed(id, error); return; }
                _devReleases.Remove(id);
                SwapDev(id, $"updated {id} to {release.Version} from {release.HtmlUrl}", null);
            });
        });
        return null;
    }

    // Worker thread: extracts a developer-mode import's release into staging. Null, or why it cannot go in.
    private static string? UnpackDev(PluginFolders folders, string id, Release release, byte[] zip, SemVer core, DateTime now)
    {
        var staging = folders.PrepareStaging(id);
        var result = Archive.Extract(new MemoryStream(zip, false), staging, true, Archive.PluginFiles, Archive.MaxEntries, Archive.MaxBytes);
        if (!result.Ok) { return result.Error; }
        var ymlPath = Path.Combine(staging, "plugin.yml");
        var parsed = File.Exists(ymlPath) ? ManifestParser.Parse(File.ReadAllText(ymlPath), id) : null;
        string? reason = null;
        if (parsed?.Manifest is not { } m) { reason = parsed == null ? "the release has no plugin.yml" : "plugin.yml: " + string.Join("; ", parsed.Errors.Select(e => e.ToString())); }
        else if (!m.Version.Equals(release.Version)) { reason = $"plugin.yml {m.Version} is not the release's {release.Version}"; }
        else if (!m.RunsOn(core)) { reason = $"needs ProLeak {m.CoreRange}"; }
        if (reason != null)
        {
            PluginFolders.DeleteDir(staging);
            return reason;
        }
        PluginFolders.WriteDevSource(staging, release.HtmlUrl, now);
        return null;
    }

    // Puts a developer-mode import's staged files in place: loaded again when it was enabled.
    private void SwapDev(string id, string done, Action<string?>? finished)
    {
        _host.Replace(id, () => _folders.Swap(id), () => _folders.Rollback(id), error =>
        {
            try
            {
                if (error == null)
                {
                    _opt.Log(done);
                    _folders.Commit(id);
                }
                else
                {
                    _errors[id] = error;
                    _opt.Log($"{id} did not load, kept the previous files: {error}");
                }
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                _opt.Log($"{id}: could not delete the previous version yet, the next start does ({e.Message})");
            }
            finally
            {
                _busy.Remove(id);
                Rescan();
                Raise();
                finished?.Invoke(error);
            }
        });
    }

    // Developer mode: each import with an update.github repo is checked for a newer release.
    private void LookDev()
    {
        if (!_opt.Dev()) { return; }
        Rescan();
        var now = _opt.Clock();
        foreach (var kv in _installed.Where(kv => kv.Value.Source?.Dev == true && kv.Value.Github != null).ToList())
        {
            var id = kv.Key;
            if (_devLooking.Contains(id)) { continue; }
            if (_devLooked.TryGetValue(id, out var last) && (last.Answered || now - last.At < RetryFailedAfter)) { continue; }
            _devLooking.Add(id);
            var installed = kv.Value.Version;
            var url = ReleaseUrl(kv.Value.Github!, _opt.ReleasesOverride);
            GetRelease(kv.Value.Github!, (text, error) =>
            {
                _devLooking.Remove(id);
                var (release, bad) = text == null ? (null, $"release lookup failed ({error})") : Release.Parse(text, _opt.AllowFile);
                _devLooked[id] = (_opt.Clock(), release != null);
                if (release == null)
                {
                    _devCheckErrors[id] = bad ?? "no release";
                    _devReleases.Remove(id);
                }
                else
                {
                    Remember(url, text!);
                    _devCheckErrors.Remove(id);
                    if (installed == null || release.Version > installed.Value) { _devReleases[id] = release; } else { _devReleases.Remove(id); }
                }
                Raise();
            });
        }
    }

    /// <summary>
    /// Uninstalls a plugin, from the registry or put in by hand: it unloads and its folder goes
    /// (its saved data stays). Null when started, else why it cannot be.
    /// </summary>
    public string? Uninstall(string id)
    {
        if (_busy.Contains(id)) { return $"busy: {id} is being installed"; }
        Rescan();
        if (!_installed.ContainsKey(id) && !Directory.Exists(_folders.Live(id))) { return $"{id} is not installed"; }
        _busy.Add(id);
        _errors.Remove(id);
        Raise();
        _host.Remove(id, () => PluginFolders.DeleteDir(_folders.Live(id)), error =>
        {
            _busy.Remove(id);
            if (error != null) { _errors[id] = error; }
            Rescan();
            Raise();
        });
        return null;
    }

    /// <summary>Replaces ProLeak's files with its latest release. Null when started, else why it cannot be.</summary>
    public string? UpdateCore()
    {
        if (_coreState == "restart") { return "restart the game to finish the ProLeak update"; }
        if (_coreState == "updating") { return "busy: ProLeak is already updating"; }
        if (_busy.Count > 0) { return "busy: a plugin is being installed; update ProLeak when it is done"; }
        var release = _coreRelease;
        if (release == null) { return "no newer ProLeak release"; }
        if (_opt.TrustedKeys.Count == 0)
        {
            return "this ProLeak build has no release key to check updates with; update with the installer";
        }
        var name = CoreAsset(release);
        _coreState = "updating";
        _coreError = null;
        Raise();
        _fetch.Fetch(release.Asset("SHA256SUMS")!, MaxTextBytes, (sumsData, error) =>
        {
            if (sumsData == null) { CoreFailed($"download failed: {error}"); return; }
            _fetch.Fetch(release.Asset("SHA256SUMS.sig")!, MaxTextBytes, (signature, sigError) =>
            {
                if (signature == null) { CoreFailed($"download failed: {sigError}"); return; }
                if (!ReleaseKeys.Verify(sumsData, signature, _opt.TrustedKeys))
                {
                    CoreFailed("SHA256SUMS does not carry a valid signature from a ProLeak release key");
                    return;
                }
                FetchCore(release, name, Encoding.UTF8.GetString(sumsData));
            });
        });
        return null;
    }

    // The signature covered SHA256SUMS; the zip must match the line SHA256SUMS gives it.
    private void FetchCore(Release release, string name, string sums)
    {
        _fetch.Fetch(release.Asset(name)!, MaxCoreBytes, (zip, zipError) =>
        {
            if (zip == null) { CoreFailed($"download failed: {zipError}"); return; }
            var gameRoot = _opt.GameRoot;
            Off(() => Sha256Sums.Matches(sums, name, zip) ? ApplyCore(gameRoot, release, zip) : $"checksum mismatch for {name}",
                error =>
                {
                    if (error != null) { CoreFailed(error); return; }
                    _coreState = "restart";
                    _opt.Log($"ProLeak {release.Tag} installed; it takes effect at the next launch");
                    Raise();
                    Updated?.Invoke(UpdateNotice.ForCore(release.Version));
                    UpdateWhenReady();
                });
        });
    }


    /// <summary>
    /// The state the Mods menu shows. <paramref name="shareIcon"/> turns a plugin's downloaded icon
    /// (its id, the file) into the address the menu shows it from, or null.
    /// </summary>
    public string StatusJson(Func<string, string, string?>? shareIcon = null)
    {
        var registry = new List<object?>();
        foreach (var e in _entries ?? Array.Empty<RegistryEntry>())
        {
            _lookups.TryGetValue(e.Id, out var look);
            _installed.TryGetValue(e.Id, out var inst);
            registry.Add(new Dictionary<string, object?>
            {
                ["id"] = e.Id,
                ["repo"] = e.Repo,
                ["description"] = e.Description,
                ["latest"] = look?.Version?.Version.ToString(),
                ["name"] = look?.Manifest?.Name,
                ["author"] = look?.Manifest?.Author,
                ["icon"] = look?.IconPath is { } icon && shareIcon != null ? shareIcon(e.Id, icon) : null,
                ["reason"] = look?.Reason,
                ["installed"] = inst?.Version?.ToString(),
                ["from_registry"] = FromRegistry(e.Id),
                ["busy"] = _busy.Contains(e.Id),
                ["error"] = _errors.TryGetValue(e.Id, out var err) ? err : null,
            });
        }
        var plugins = new Dictionary<string, object?>();
        foreach (var kv in _installed)
        {
            var dev = kv.Value.Source?.Dev == true;
            plugins[kv.Key] = new Dictionary<string, object?>
            {
                ["from_registry"] = FromRegistry(kv.Key),
                ["dev"] = dev,
                ["update"] = UpdateFor(kv.Key)?.ToString(),
                ["busy"] = _busy.Contains(kv.Key),
                ["error"] = _errors.TryGetValue(kv.Key, out var err) ? err : null,
                ["check_error"] = dev ? (_devCheckErrors.TryGetValue(kv.Key, out var devError) ? devError : null)
                    : FromRegistry(kv.Key) && _lookups.TryGetValue(kv.Key, out var look) && look.Version == null ? look.Reason : null,
            };
        }
        return Json.Write(new Dictionary<string, object?>
        {
            ["checking"] = _checking,
            ["error"] = _registryError,
            ["registry"] = registry,
            ["plugins"] = plugins,
            ["core"] = new Dictionary<string, object?>
            {
                ["current"] = _opt.CoreVersion.ToString(),
                ["latest"] = _coreRelease?.Version.ToString(),
                ["notes"] = _coreRelease?.HtmlUrl,
                ["state"] = _coreState,
                ["error"] = _coreError,
                ["check_error"] = _coreCheckError,
            },
        });
    }

    private string? Begin(string id, bool mustBeInstalled)
    {
        if (_entries == null) { return _registryError ?? "the plugin registry is not loaded yet"; }
        var entry = _entries.FirstOrDefault(e => e.Id == id);
        if (entry.Id == null) { return $"{id} is not in the registry"; }
        if (_busy.Contains(id)) { return $"busy: {id} is already being installed"; }
        if (_coreState == "restart") { return "restart the game to finish the ProLeak update first"; }
        if (_coreState == "updating") { return "busy: ProLeak is updating; try again when it is done"; }
        Rescan();
        if (_installed.TryGetValue(id, out var inst))
        {
            if (inst.Source == null) { return $"a plugin with the id {id} is already installed by hand"; }
            if (inst.Source.Dev) { return $"{id} was imported in developer mode"; }
            if (!FromRegistry(id)) { return $"{id} was installed from another repo ({inst.Source.Repo})"; }
        }
        else if (mustBeInstalled) { return $"{id} is not installed"; }
        var installed = inst?.Version;
        var version = entry.Latest;
        if (installed != null && version.Version <= installed.Value) { return $"{id} {installed} is already installed"; }
        if (_lookups.TryGetValue(id, out var look) && look.Version is { } looked && looked.Equals(version) && look.Reason != null) { return look.Reason; }
        _busy.Add(id);
        _errors.Remove(id);
        Raise();
        _fetch.Fetch(ArchiveUrl(entry.Repo, version.Commit, _opt.ReleasesOverride), Archive.MaxBytes, (zip, zipError) =>
        {
            if (zip == null) { PluginFailed(id, $"download failed ({zipError})"); return; }
            if (version.Bundle is not { } bundle)
            {
                Stage(entry, version, zip, null, installed != null);
                return;
            }
            _fetch.Fetch(bundle.Url, bundle.Size, (built, bundleError) =>
            {
                if (built == null) { PluginFailed(id, $"bundle download failed ({bundleError})"); return; }
                if (built.LongLength != bundle.Size || !Sha256Sums.Hex(built).Equals(bundle.Sha256, StringComparison.Ordinal))
                {
                    PluginFailed(id, "its bundle is not the one the registry built (checksum mismatch)");
                    return;
                }
                Stage(entry, version, zip, built, installed != null);
            });
        });
        return null;
    }

    private sealed class Staged
    {
        public string? Error;
        public IReadOnlyList<string> Skipped = Array.Empty<string>();
        // The plugin's name in the staged plugin.yml.
        public string Name = "";
    }

    private void Stage(RegistryEntry entry, RegistryVersion version, byte[] zip, byte[]? bundle, bool update)
    {
        var id = entry.Id;
        var folders = _folders;
        var core = _opt.CoreVersion;
        var now = _opt.Clock();
        Off(() => Unpack(folders, entry, version, zip, bundle, core, now), e => new Staged { Error = e }, staged =>
        {
            if (staged.Skipped.Count > 0)
            {
                _opt.Log($"{id} {version.Version}: skipped files a plugin may not contain: {string.Join(", ", staged.Skipped)}");
            }
            if (staged.Error != null) { PluginFailed(id, staged.Error); return; }
            Swap(entry, version, update ? staged.Name : null);
        });
    }

    // Worker thread: extracts the archive into staging, with the registry's bundle (checked already), and checks what it holds.
    private static Staged Unpack(PluginFolders folders, RegistryEntry entry, RegistryVersion version, byte[] zip, byte[]? bundle, SemVer core,
        DateTime now)
    {
        var staging = folders.PrepareStaging(entry.Id);
        var result = Archive.Extract(new MemoryStream(zip, false), staging, true, Archive.PluginFiles, Archive.MaxEntries, Archive.MaxBytes);
        if (!result.Ok) { return new Staged { Error = result.Error }; }
        if (bundle != null) { File.WriteAllBytes(Path.Combine(staging, Archive.BundleFile), bundle); }
        else if (Archive.HasBundleSources(result.Skipped))
        {
            Directory.Delete(staging, true);
            return new Staged { Error = "the registry has not built its bundle yet", Skipped = result.Skipped };
        }
        var ymlPath = Path.Combine(staging, "plugin.yml");
        var yml = File.Exists(ymlPath) ? File.ReadAllText(ymlPath) : null;
        var (manifest, reason) = InstallCheck.Check(yml, entry, version, core);
        if (reason != null)
        {
            Directory.Delete(staging, true);
            return new Staged { Error = reason, Skipped = result.Skipped };
        }
        PluginFolders.WriteSource(staging, entry.Repo, version.Commit, now);
        return new Staged { Skipped = result.Skipped, Name = manifest!.Name };
    }

    // Puts the staged files in place; an update (named by <paramref name="updatedName"/>) that loads raises its notice.
    private void Swap(RegistryEntry entry, RegistryVersion version, string? updatedName)
    {
        var id = entry.Id;
        _host.Replace(id, () => _folders.Swap(id), () => _folders.Rollback(id), error =>
        {
            try
            {
                if (error == null)
                {
                    _opt.Log($"installed {id} {version.Version} from {entry.Repo} at {version.Commit}");
                    _folders.Commit(id);
                    if (updatedName != null) { Updated?.Invoke(UpdateNotice.ForPlugin(updatedName, version)); }
                }
                else
                {
                    _errors[id] = error;
                    _opt.Log($"{id} {version.Version} did not load, kept the previous files: {error}");
                }
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                _opt.Log($"{id}: could not delete the previous version yet, the next start does ({e.Message})");
            }
            finally
            {
                _busy.Remove(id);
                Rescan();
                Raise();
            }
        });
    }

    // Worker thread: extracts the verified release and swaps ProLeak's files. Null on success.
    private static string? ApplyCore(string gameRoot, Release release, byte[] zip)
    {
        var update = Path.Combine(gameRoot, "ProLeak", "update");
        var staged = Path.Combine(update, release.Version.ToString());
        if (Directory.Exists(update)) { Directory.Delete(update, true); }
        Directory.CreateDirectory(update);
        var result = Archive.Extract(new MemoryStream(zip, false), staged, false, SelfUpdate.Managed, Archive.MaxEntries, 4 * MaxCoreBytes);
        var error = result.Ok ? SelfUpdate.Apply(SelfUpdate.Plan(staged, gameRoot), staged, gameRoot) : result.Error;
        if (error != null) { Directory.Delete(update, true); }
        return error;
    }

    // Runs work on the worker; any exception it throws becomes an error result on the main thread.
    private void Off<T>(Func<T> work, Func<string, T> failed, Action<T> done)
    {
        _worker.Run(() =>
        {
            try
            {
                return work();
            }
            catch (Exception e)
            {
                return failed(e.Message);
            }
        }, done);
    }

    private void Off(Func<string?> work, Action<string?> done) => Off(work, e => e, done);

    private void CheckCore()
    {
        _coreChecking = true;
        GetRelease(_opt.CoreRepo, (text, error) =>
        {
            _coreChecking = false;
            try { CoreLooked(text, error); }
            finally { UpdateWhenReady(); }
        });
    }

    // A repo's latest release, as the API answers releases/latest. Every API request counts
    // against GitHub's rate limit (a 304 too, without a token), and the answer changes with each
    // download count. The release page's redirect, outside the API, names the latest tag, and this
    // asks the API only for a tag the saved answer lacks.
    private void GetRelease(string repo, Action<string?, string?> done)
    {
        var url = ReleaseUrl(repo, _opt.ReleasesOverride);
        if (_opt.ReleasesOverride != null)
        {
            Get(url, true, MaxTextBytes, done);
            return;
        }
        _fetch.Locate(LatestPageUrl(repo), (location, error) =>
        {
            var saved = Cache().TryGetValue(url, out var hit) ? hit : null;
            if (location == null && saved != null)
            {
                _opt.Log($"kept the saved answer of {url}: the release page could not be read ({error})");
                Use(saved, done);
                return;
            }
            if (location != null && location.EndsWith("/releases", StringComparison.Ordinal))
            {
                done(null, "the repository has no release");
                return;
            }
            if (saved != null && location != null && TagOf(location) is { } tag && Release.TagOf(saved.Body) == tag)
            {
                Use(saved, done);
                return;
            }
            Get(url, true, MaxTextBytes, done);
        });
    }

    // The tag a release page redirects to, or null for another address.
    private static string? TagOf(string location)
    {
        const string Marker = "/releases/tag/";
        var at = location.LastIndexOf(Marker, StringComparison.Ordinal);
        return at < 0 ? null : Uri.UnescapeDataString(location.Substring(at + Marker.Length));
    }

    private void CoreLooked(string? text, string? error)
    {
        if (text == null) { CoreCheckFailed($"ProLeak's latest release could not be looked up ({error})"); return; }
        var (release, bad) = Release.Parse(text, _opt.AllowFile);
        if (release == null) { CoreCheckFailed($"ProLeak's latest release is invalid: {bad}"); return; }
        _coreCheckError = null;
        Remember(ReleaseUrl(_opt.CoreRepo, _opt.ReleasesOverride), text);
        if (release.Version <= _opt.CoreVersion) { return; }
        if (release.Asset(CoreAsset(release)) == null || release.Asset("SHA256SUMS") == null || release.Asset("SHA256SUMS.sig") == null)
        {
            _opt.Log($"ProLeak {release.Tag} lacks {CoreAsset(release)}, SHA256SUMS or SHA256SUMS.sig; not offered");
            return;
        }
        _coreRelease = release;
        Raise();
        // An update already running or installed is not started again by a later check.
        if (_coreState is "updating" or "restart") { return; }
        if (_opt.ApplyUpdates && _opt.TrustedKeys.Count > 0 && UpdateCore() is { } why) { _opt.Log($"ProLeak update: {why}"); }
    }

    // Once a check has the registry, ProLeak's release and every installed registry plugin's
    // lookup, and a ProLeak update it started has finished: each installed registry plugin with an
    // approved update that fits the running ProLeak updates. After a ProLeak update they wait for
    // the restart.
    private void UpdateWhenReady()
    {
        if (!_opt.ApplyUpdates || _updatesDone || _checking || _entries == null || _coreChecking || _looking.Count > 0 || _coreState == "updating") { return; }
        _updatesDone = true;
        if (_coreState == "restart") { return; }
        // A developer-mode import updates only when asked.
        foreach (var id in _installed.Keys.Where(id => !IsDev(id) && !_busy.Contains(id) && UpdateFor(id) != null).ToList())
        {
            if (Update(id) is { } why) { _opt.Log($"{id}: update: {why}"); }
        }
    }

    private static string CoreAsset(Release release) => $"ProLeak_{release.Version}.zip";

    private void Look(RegistryEntry entry)
    {
        if (!_looking.Add(entry.Id)) { return; }
        var version = entry.Latest;
        var manifestUrl = ManifestUrl(entry.Repo, version.Commit, _opt.ReleasesOverride);
        Get(manifestUrl, false, ManifestParser.MaxBytes, (yml, ymlError) =>
        {
            if (yml == null) { Looked(entry, null, $"plugin.yml lookup failed ({ymlError})"); return; }
            var manifest = ManifestParser.Parse(yml, entry.Id).Manifest;
            if (manifest != null) { Remember(manifestUrl, yml); }
            var reason = InstallCheck.Check(yml, entry, version, _opt.CoreVersion).Reason;
            // The icon is a nicety: one that cannot be read leaves the entry without it, and the
            // Mods menu shows ProLeak's helmet.
            var icon = manifest?.Icon;
            if (icon == null)
            {
                Looked(entry, version, reason, manifest, null);
                return;
            }
            var saved = IconFile(entry.Id, version.Version.ToString(), icon);
            if (File.Exists(saved))
            {
                Looked(entry, version, reason, manifest, saved);
                return;
            }
            _fetch.Fetch(IconUrl(entry.Repo, version.Commit, icon, _opt.ReleasesOverride), PluginManifest.MostIconBytes, (bytes, _) =>
            {
                Looked(entry, version, reason, manifest, bytes != null && PluginIcon.IsPicture(bytes) && Save(saved, bytes) ? saved : null);
            });
        });
    }

    private void Looked(RegistryEntry entry, RegistryVersion? version, string? reason, PluginManifest? manifest = null, string? iconPath = null)
    {
        _looking.Remove(entry.Id);
        _lookups[entry.Id] = new Lookup { Version = version, Reason = reason, At = _opt.Clock(), Manifest = manifest, IconPath = iconPath };
        Raise();
        UpdateWhenReady();
    }

    // A plugin's downloaded icon, by its id and approved version (a new version brings its own).
    private string IconFile(string id, string version, string icon) =>
        Path.Combine(Path.GetDirectoryName(_cachePath)!, "icons", $"{id}-{Sanitize(version)}{Path.GetExtension(icon).ToLowerInvariant()}");

    private static string Sanitize(string tag) => new(tag.Select(c => char.IsLetterOrDigit(c) || c == '.' || c == '-' ? c : '_').ToArray());

    private static bool Save(string path, byte[] bytes)
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.WriteAllBytes(path, bytes);
            return true;
        }
        catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { return false; }
    }

    private bool FromRegistry(string id)
    {
        if (_entries == null || !_installed.TryGetValue(id, out var inst) || inst.Source == null) { return false; }
        var entry = _entries.FirstOrDefault(e => e.Id == id);
        return entry.Id != null && string.Equals(inst.Source.Repo, entry.Repo, StringComparison.OrdinalIgnoreCase);
    }

    private SemVer? UpdateFor(string id)
    {
        if (IsDev(id))
        {
            return _opt.Dev() && _devReleases.TryGetValue(id, out var release)
                && (_installed[id].Version is not { } have || release.Version > have) ? release.Version : null;
        }
        if (!FromRegistry(id) || !_lookups.TryGetValue(id, out var look) || look.Version is not { } version || look.Reason != null) { return null; }
        var installed = _installed[id].Version;
        return installed == null || version.Version > installed.Value ? version.Version : null;
    }

    private void Rescan()
    {
        var found = new Dictionary<string, Installed>(StringComparer.Ordinal);
        var root = Path.Combine(_opt.GameRoot, "ProLeak", "plugins");
        if (Directory.Exists(root))
        {
            foreach (var dir in Directory.GetDirectories(root))
            {
                var id = Path.GetFileName(dir);
                var yml = Path.Combine(dir, "plugin.yml");
                var manifest = File.Exists(yml) ? ManifestParser.Parse(File.ReadAllText(yml), id).Manifest : null;
                found[id] = new Installed { Version = manifest?.Version, Source = _folders.ReadSource(id), Github = manifest?.UpdateGithub };
            }
        }
        _installed = found;
    }

    private void CoreCheckFailed(string message)
    {
        _coreCheckError = message;
        _opt.Log(message);
        Raise();
    }

    private void RegistryFailed(string message)
    {
        _registryError = message;
        _checking = false;
        _opt.Log(message);
        Raise();
    }

    private void PluginFailed(string id, string message)
    {
        _errors[id] = message;
        _busy.Remove(id);
        _opt.Log($"{id}: {message}");
        Raise();
    }

    private void CoreFailed(string message)
    {
        _coreState = "failed";
        _coreError = message;
        _opt.Log($"ProLeak update failed: {message}");
        Raise();
        UpdateWhenReady();
    }

    private void Raise() => Changed?.Invoke();

    // Reads a URL through the cache. A URL whose answer <paramref name="changes"/> is fetched again
    // at each check with the saved copy's ETag: a 304 or a failure serves the copy. A URL that
    // never changes (a file at a commit) comes from its saved copy alone.
    private void Get(string url, bool changes, long maxBytes, Action<string?, string?> done)
    {
        // Local files (the dev override) are read every time, so an edited fixture shows at once.
        if (url.StartsWith("file://", StringComparison.Ordinal))
        {
            _fetch.Fetch(url, maxBytes, (data, error) => done(data == null ? null : Encoding.UTF8.GetString(data), error));
            return;
        }
        var saved = Cache().TryGetValue(url, out var hit) ? hit : null;
        if (saved != null && !changes)
        {
            Use(saved, done);
            return;
        }
        _fetch.FetchIfChanged(url, maxBytes, saved?.ETag, answer =>
        {
            if (answer.Data != null)
            {
                var text = Encoding.UTF8.GetString(answer.Data);
                _fetched[url] = (text, answer.ETag);
                done(text, null);
            }
            else if (saved != null && answer.Unchanged) { Use(saved, done); }
            else if (saved != null)
            {
                _opt.Log($"kept the saved answer of {url} ({answer.Error})");
                Use(saved, done);
            }
            else { done(null, answer.Error ?? "the server answered 304 for an answer not saved"); }
        });
    }

    private void Use(Saved saved, Action<string?, string?> done)
    {
        saved.At = _opt.Clock();
        done(saved.Body, null);
    }

    // Saves an answer once its caller has parsed it, so a bad answer is fetched again next time.
    private void Remember(string url, string text)
    {
        if (url.StartsWith("file://", StringComparison.Ordinal)) { return; }
        var etag = _fetched.TryGetValue(url, out var fresh) && fresh.Body == text ? fresh.ETag : null;
        _fetched.Remove(url);
        if (Cache().TryGetValue(url, out var hit) && hit.Body == text)
        {
            hit.At = _opt.Clock();
            hit.ETag = etag ?? hit.ETag;
        }
        else { Cache()[url] = new Saved { At = _opt.Clock(), Body = text, ETag = etag }; }
        SaveCache();
    }

    private Dictionary<string, Saved> Cache()
    {
        if (_cache != null) { return _cache; }
        _cache = new Dictionary<string, Saved>(StringComparer.Ordinal);
        try
        {
            if (File.Exists(_cachePath) && JsonTree.Parse(File.ReadAllText(_cachePath)) is IReadOnlyDictionary<string, object?> root)
            {
                foreach (var kv in root)
                {
                    if (kv.Value is IReadOnlyDictionary<string, object?> e && JsonTree.Str(e, "body") is string body &&
                        DateTime.TryParse(JsonTree.Str(e, "at"), CultureInfo.InvariantCulture,
                            DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out var at))
                    {
                        _cache[kv.Key] = new Saved { At = at, Body = body, ETag = JsonTree.Str(e, "etag") };
                    }
                }
            }
        }
        catch (Exception e) when (e is ArgumentException || e is IOException)
        {
            _opt.Log($"ignored an unreadable cache: {e.Message}");
        }
        return _cache;
    }

    private void SaveCache()
    {
        var data = new Dictionary<string, object?>();
        var now = _opt.Clock();
        var cache = Cache();
        foreach (var kv in cache.Where(kv => now - kv.Value.At > KeepUnused).ToList()) { cache.Remove(kv.Key); }
        foreach (var kv in cache)
        {
            data[kv.Key] = new Dictionary<string, object?>
            {
                ["at"] = kv.Value.At.ToString("o", CultureInfo.InvariantCulture),
                ["body"] = kv.Value.Body,
                ["etag"] = kv.Value.ETag,
            };
        }
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(_cachePath)!);
            File.WriteAllText(_cachePath, Json.Write(data));
        }
        catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
        {
            _opt.Log($"could not write the cache: {e.Message}");
        }
    }
}
