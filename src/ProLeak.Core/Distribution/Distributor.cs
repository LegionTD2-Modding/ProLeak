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

/// <summary>Downloads a URL. <paramref name="done"/> runs on the main thread with the bytes or an error.</summary>
public interface IFetch
{
    void Fetch(string url, long maxBytes, Action<byte[]?, string?> done);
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
    private static readonly TimeSpan CacheFor = TimeSpan.FromHours(1);
    private static readonly TimeSpan RetryFailedAfter = TimeSpan.FromMinutes(1);

    private sealed class Lookup
    {
        public Release? Release;
        public string? Reason;
        public DateTime At;
        // From the approved commit's plugin.yml: its name and author, and its icon once downloaded.
        public PluginManifest? Manifest;
        public string? IconPath;
    }

    // A lookup holds for the hour the cache does; one that never read a plugin.yml, for a minute.
    private bool Current(Lookup look) => _opt.Clock() - look.At < (look.Release != null ? CacheFor : RetryFailedAfter);

    private sealed class Installed
    {
        public SemVer? Version;
        public PluginSource? Source;
    }

    private readonly DistributorOptions _opt;
    private readonly IFetch _fetch;
    private readonly IPluginHost _host;
    private readonly IWorker _worker;
    private readonly PluginFolders _folders;
    private readonly string _cachePath;
    private Dictionary<string, (DateTime At, string Body)>? _cache;

    private IReadOnlyList<RegistryEntry>? _entries;
    private string? _registryError;
    private bool _checking;
    private bool _coreChecking;
    private string? _coreCheckError;
    private readonly Dictionary<string, Lookup> _lookups = new(StringComparer.Ordinal);
    private readonly HashSet<string> _looking = new(StringComparer.Ordinal);
    private readonly HashSet<string> _busy = new(StringComparer.Ordinal);
    private readonly Dictionary<string, string> _errors = new(StringComparer.Ordinal);
    private Dictionary<string, Installed> _installed = new(StringComparer.Ordinal);

    private Release? _coreRelease;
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

    /// <summary>Raised on the main thread whenever <see cref="StatusJson"/> would change.</summary>
    public event Action? Changed;

    public static string ReleaseUrl(string repo, string? releasesOverride = null) =>
        releasesOverride == null ? $"https://api.github.com/repos/{repo}/releases/latest" : FileUrl(releasesOverride, repo, "release.json");

    public static string ManifestUrl(string repo, string tag, string? releasesOverride = null) =>
        releasesOverride == null ? $"https://raw.githubusercontent.com/{repo}/{tag}/plugin.yml" : FileUrl(releasesOverride, repo, "plugin.yml");

    /// <summary>The picture of a plugin without an icon, as the plugin list shows it: its GitHub owner's.</summary>
    public static string OwnerPictureUrl(string repo) => $"https://github.com/{repo.Split('/')[0]}.png?size=96";

    /// <summary>Where a plugin's icon is read from: the file at its approved commit.</summary>
    public static string IconUrl(string repo, string tag, string icon, string? releasesOverride = null) =>
        releasesOverride == null ? $"https://raw.githubusercontent.com/{repo}/{tag}/{icon}" : FileUrl(releasesOverride, repo, icon);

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
    public bool Checking => _checking || _coreChecking || _looking.Count > 0;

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
            foreach (var kv in _lookups.Where(kv => FromRegistry(kv.Key) && kv.Value.Release == null && kv.Value.Reason != null))
            {
                failures.Add($"{kv.Key}: {kv.Value.Reason}");
            }
            return failures;
        }
    }

    /// <summary>Reads the registry and checks installed registry plugins and ProLeak for newer releases.</summary>
    public void Start()
    {
        Rescan();
        _checking = true;
        Raise();
        Get(_opt.AuthorityUrl, true, MaxTextBytes, (text, error) =>
        {
            if (text == null) { RegistryFailed($"the plugin registry could not be reached ({error})"); return; }
            var (url, bad) = Authority.Parse(text, _opt.AllowFile);
            if (url == null) { RegistryFailed($"the plugin registry is invalid: {bad}"); return; }
            Remember(_opt.AuthorityUrl, text);
            Get(url, true, MaxTextBytes, (regText, regError) =>
            {
                if (regText == null) { RegistryFailed($"the plugin registry could not be reached ({regError})"); return; }
                var (entries, regBad) = Registry.Parse(regText);
                if (regBad != null) { RegistryFailed($"the plugin registry is invalid: {regBad}"); return; }
                Remember(url, regText);
                _entries = entries;
                _registryError = null;
                _opt.Log($"plugin registry: {entries.Count} plugins");
                _checking = false;
                foreach (var e in entries.Where(e => FromRegistry(e.Id))) { Look(e); }
                Raise();
            });
        });
        CheckCore();
    }

    /// <summary>Looks up the latest release of every registry plugin without a current lookup, and of every developer-mode import.</summary>
    public void Browse()
    {
        if (_entries == null) { return; }
        foreach (var e in _entries.Where(e => !_lookups.TryGetValue(e.Id, out var look) || !Current(look))) { Look(e); }
    }

    /// <summary>Installs (or updates) a registry plugin. Null when started, else why it cannot be.</summary>
    public string? Install(string id) => Begin(id, mustBeInstalled: false);

    /// <summary>
    /// Updates an installed registry plugin, or a developer-mode import to its newer GitHub
    /// release. Null when started, else why it cannot be.
    /// </summary>
    public string? Update(string id) => Begin(id, mustBeInstalled: true);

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
                ["latest"] = look?.Release?.Version.ToString(),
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
            plugins[kv.Key] = new Dictionary<string, object?>
            {
                ["from_registry"] = FromRegistry(kv.Key),
                ["update"] = UpdateFor(kv.Key)?.ToString(),
                ["busy"] = _busy.Contains(kv.Key),
                ["error"] = _errors.TryGetValue(kv.Key, out var err) ? err : null,
                ["check_error"] = FromRegistry(kv.Key) && _lookups.TryGetValue(kv.Key, out var look) && look.Release == null
                    ? look.Reason : null,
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
            if (!FromRegistry(id)) { return $"{id} was installed from another repo ({inst.Source.Repo})"; }
        }
        else if (mustBeInstalled) { return $"{id} is not installed"; }
        var installed = inst?.Version;
        if (_lookups.TryGetValue(id, out var look) && look.Release != null && Current(look))
        {
            if (installed != null && look.Release.Version <= installed.Value) { return $"{id} {installed} is already installed"; }
            if (look.Reason != null) { return look.Reason; }
        }
        _busy.Add(id);
        _errors.Remove(id);
        Raise();
        Get(ReleaseUrl(entry.Repo, _opt.ReleasesOverride), true, MaxTextBytes, (text, error) =>
        {
            if (text == null) { PluginFailed(id, $"release lookup failed ({error})"); return; }
            var (release, bad) = Release.Parse(text, _opt.AllowFile);
            if (release == null) { PluginFailed(id, bad!); return; }
            Remember(ReleaseUrl(entry.Repo, _opt.ReleasesOverride), text);
            if (installed != null && release.Version <= installed.Value)
            {
                PluginFailed(id, $"{id} {installed} is already installed");
                return;
            }
            _fetch.Fetch(release.ZipballUrl, Archive.MaxBytes, (zip, zipError) =>
            {
                if (zip == null) { PluginFailed(id, $"download failed ({zipError})"); return; }
                Stage(entry, release, zip);
            });
        });
        return null;
    }

    private sealed class Staged
    {
        public string? Error;
        public IReadOnlyList<string> Skipped = Array.Empty<string>();
    }

    private void Stage(RegistryEntry entry, Release release, byte[] zip)
    {
        var id = entry.Id;
        var folders = _folders;
        var core = _opt.CoreVersion;
        var now = _opt.Clock();
        Off(() => Unpack(folders, entry, release, zip, core, now), e => new Staged { Error = e }, staged =>
        {
            if (staged.Skipped.Count > 0)
            {
                _opt.Log($"{id} {release.Tag}: skipped files a plugin may not contain: {string.Join(", ", staged.Skipped)}");
            }
            if (staged.Error != null) { PluginFailed(id, staged.Error); return; }
            Swap(entry, release);
        });
    }

    // Worker thread: extracts the archive into staging and checks what it holds.
    private static Staged Unpack(PluginFolders folders, RegistryEntry entry, Release release, byte[] zip, SemVer core, DateTime now)
    {
        var staging = folders.PrepareStaging(entry.Id);
        var result = Archive.Extract(new MemoryStream(zip, false), staging, true, Archive.PluginFiles, Archive.MaxEntries, Archive.MaxBytes);
        if (!result.Ok) { return new Staged { Error = result.Error }; }
        var ymlPath = Path.Combine(staging, "plugin.yml");
        var yml = File.Exists(ymlPath) ? File.ReadAllText(ymlPath) : null;
        var (_, reason) = InstallCheck.Check(yml, entry, release, core);
        if (reason != null)
        {
            Directory.Delete(staging, true);
            return new Staged { Error = reason, Skipped = result.Skipped };
        }
        PluginFolders.WriteSource(staging, entry.Repo, release.Tag, now);
        return new Staged { Skipped = result.Skipped };
    }

    private void Swap(RegistryEntry entry, Release release)
    {
        var id = entry.Id;
        _host.Replace(id, () => _folders.Swap(id), () => _folders.Rollback(id), error =>
        {
            try
            {
                if (error == null)
                {
                    _opt.Log($"installed {id} {release.Tag} from {entry.Repo}");
                    _folders.Commit(id);
                }
                else
                {
                    _errors[id] = error;
                    _opt.Log($"{id} {release.Tag} did not load, kept the previous files: {error}");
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
        Get(ReleaseUrl(_opt.CoreRepo, _opt.ReleasesOverride), true, MaxTextBytes, (text, error) =>
        {
            _coreChecking = false;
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
        });
    }

    private static string CoreAsset(Release release) => $"ProLeak_{release.Version}.zip";

    private void Look(RegistryEntry entry)
    {
        if (!_looking.Add(entry.Id)) { return; }
        Get(ReleaseUrl(entry.Repo, _opt.ReleasesOverride), true, MaxTextBytes, (text, error) =>
        {
            if (text == null) { Looked(entry, null, $"release lookup failed ({error})"); return; }
            var (release, bad) = Release.Parse(text, _opt.AllowFile);
            if (release == null) { Looked(entry, null, bad); return; }
            Remember(ReleaseUrl(entry.Repo, _opt.ReleasesOverride), text);
            var manifestUrl = ManifestUrl(entry.Repo, release.Tag, _opt.ReleasesOverride);
            Get(manifestUrl, true, ManifestParser.MaxBytes, (yml, ymlError) =>
            {
                var manifest = yml == null ? null : ManifestParser.Parse(yml, entry.Id).Manifest;
                if (manifest != null) { Remember(manifestUrl, yml!); }
                var reason = yml == null ? $"plugin.yml lookup failed ({ymlError})" : InstallCheck.Check(yml, entry, release, _opt.CoreVersion).Reason;
                // The icon is a nicety: one that cannot be read leaves the entry without it, and the
                // Mods menu shows ProLeak's helmet.
                var icon = manifest?.Icon;
                if (icon == null && _opt.ReleasesOverride != null)
                {
                    Looked(entry, release, reason, manifest, null);
                    return;
                }
                var saved = IconFile(entry.Id, icon == null ? "owner" : release.Tag, icon ?? ".png");
                if (File.Exists(saved))
                {
                    Looked(entry, release, reason, manifest, saved);
                    return;
                }
                var from = icon == null ? OwnerPictureUrl(entry.Repo) : IconUrl(entry.Repo, release.Tag, icon, _opt.ReleasesOverride);
                _fetch.Fetch(from, PluginManifest.MostIconBytes, (bytes, _) =>
                {
                    Looked(entry, release, reason, manifest, bytes != null && PluginIcon.IsPicture(bytes) && Save(saved, bytes) ? saved : null);
                });
            });
        });
    }

    private void Looked(RegistryEntry entry, Release? release, string? reason, PluginManifest? manifest = null, string? iconPath = null)
    {
        _looking.Remove(entry.Id);
        _lookups[entry.Id] = new Lookup { Release = release, Reason = reason, At = _opt.Clock(), Manifest = manifest, IconPath = iconPath };
        Raise();
    }

    // A plugin's downloaded icon, by its id and approved version (a new version brings its own).
    private string IconFile(string id, string tag, string icon) =>
        Path.Combine(Path.GetDirectoryName(_cachePath)!, "icons", $"{id}-{Sanitize(tag)}{Path.GetExtension(icon).ToLowerInvariant()}");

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
        if (!FromRegistry(id) || !_lookups.TryGetValue(id, out var look) || look.Release == null || look.Reason != null) { return null; }
        var installed = _installed[id].Version;
        return installed == null || look.Release.Version > installed.Value ? look.Release.Version : null;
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
                SemVer? version = null;
                if (File.Exists(yml)) { version = ManifestParser.Parse(File.ReadAllText(yml), id).Manifest?.Version; }
                found[id] = new Installed { Version = version, Source = _folders.ReadSource(id) };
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
    }

    private void Raise() => Changed?.Invoke();

    private void Get(string url, bool cacheable, long maxBytes, Action<string?, string?> done)
    {
        // Local files (the dev override) are read every time, so an edited fixture shows at once.
        cacheable = cacheable && !url.StartsWith("file://", StringComparison.Ordinal);
        var now = _opt.Clock();
        if (cacheable && Cache().TryGetValue(url, out var hit) && now - hit.At < CacheFor && now >= hit.At)
        {
            done(hit.Body, null);
            return;
        }
        _fetch.Fetch(url, maxBytes, (data, error) => done(data == null ? null : Encoding.UTF8.GetString(data), error));
    }

    // Caches an answer once its caller has parsed it, so a bad answer is fetched again next time.
    private void Remember(string url, string text)
    {
        if (url.StartsWith("file://", StringComparison.Ordinal)) { return; }
        if (Cache().TryGetValue(url, out var hit) && hit.Body == text && _opt.Clock() - hit.At < CacheFor) { return; }
        Cache()[url] = (_opt.Clock(), text);
        SaveCache();
    }

    private Dictionary<string, (DateTime At, string Body)> Cache()
    {
        if (_cache != null) { return _cache; }
        _cache = new Dictionary<string, (DateTime, string)>(StringComparer.Ordinal);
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
                        _cache[kv.Key] = (at, body);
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
        foreach (var kv in _cache!.Where(kv => now - kv.Value.At < CacheFor))
        {
            data[kv.Key] = new Dictionary<string, object?>
            {
                ["at"] = kv.Value.At.ToString("o", CultureInfo.InvariantCulture),
                ["body"] = kv.Value.Body,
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
