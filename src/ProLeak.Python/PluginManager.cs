using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using ProLeak.Core.Config;
using ProLeak.Core.Distribution;
using ProLeak.Core.Events;
using ProLeak.Core.Logging;
using ProLeak.Core.Manifest;
using ProLeak.Core.Ownership;
using ProLeak.Core.Runtime;
using ProLeak.Core.Versioning;
using Python.Runtime;

namespace ProLeak.Python;

public enum PluginState { Discovered, Loaded, Disabled, Faulted, Refused, Unavailable }

public enum PluginRequestKind { Reload, Unload, Enable, Disable, Fault, Resume }

public sealed class PluginInfo
{
    internal PluginInfo(string id, string dir)
    {
        Id = id;
        Dir = dir;
    }

    public string Id { get; }
    public string Dir { get; }
    public PluginManifest? Manifest { get; internal set; }
    public PluginState State { get; internal set; } = PluginState.Discovered;
    public string Reason { get; internal set; } = "";
    public string ModuleName { get; internal set; } = "";
    public int LoadRank { get; internal set; } = int.MaxValue;
    /// <summary>Its module and <c>on_load</c> are running.</summary>
    public bool Loading { get; internal set; }
    internal IDictionary<string, object?> Settings { get; set; } = new Dictionary<string, object?>();

    /// <summary>Settings the plugin declared from its code since it last loaded.</summary>
    internal List<SettingSpec> Declared { get; } = new();

    /// <summary>Saved values of settings not declared (yet) this session; kept in the file.</summary>
    internal IDictionary<string, string?> Undeclared { get; set; } = new Dictionary<string, string?>();

    internal volatile bool Active;
}

/// <summary>
/// Discovers, orders, loads and unloads plugins. Every state change happens on the main
/// thread; requests made during dispatch wait for <see cref="ProcessRequests"/>.
/// </summary>
public sealed class PluginManager : IHandlerFaults, IPluginHost
{
    private readonly PythonHost _host;
    private readonly PluginPaths _paths;
    private readonly CoreConfig _config;
    private readonly OwnershipRegistry _owners;
    private readonly LogHub _log;
    private readonly FaultTracker _faults;
    // Handlers stopped because they hang: a plugin faults on the third within 10 s.
    private readonly FaultTracker _overruns;
    public const int Overruns = 3;
    private readonly SlowCalls _slow;
    private readonly SemVer _core;
    private readonly Dictionary<string, PluginInfo> _plugins = new(StringComparer.Ordinal);
    private readonly ConcurrentQueue<(PluginRequestKind Kind, string Id, string Reason)> _requests = new();
    private readonly ConcurrentQueue<(string Id, Action Swap, Action Rollback, Action<string?> Done)> _replacements = new();
    private readonly ConcurrentQueue<(string Id, Action Delete, Action<string?> Done)> _removals = new();
    private int _nextRank;

    public PluginManager(PythonHost host, PluginPaths paths, CoreConfig config, OwnershipRegistry owners,
        LogHub log, FaultTracker faults, SemVer coreVersion)
    {
        _host = host;
        _paths = paths;
        _config = config;
        _owners = owners;
        _log = log;
        _faults = faults;
        _overruns = new FaultTracker(faults.Clock, Overruns);
        _slow = new SlowCalls(faults.Clock);
        _core = coreVersion;
    }

    /// <summary>Whether a need is an event, an action or a feature ProLeak knows.</summary>
    public Func<string, bool> KnownRequirement { get; set; } = _ => true;

    /// <summary>What may run on the running game (null: everything).</summary>
    public Func<ProLeak.Core.Drift.FeatureStates?> Features { get; set; } = () => null;

    public event Action<string, string, Exception>? HandlerFaulted;
    public event Action<string, string, string, bool>? ErrorReported;
    public event Action<PluginInfo>? StateChanged;

    public IReadOnlyList<PluginInfo> Plugins =>
        _plugins.Values.OrderBy(p => p.LoadRank).ThenBy(p => p.Id, StringComparer.Ordinal).ToList();

    public PluginInfo? Find(string id) => _plugins.TryGetValue(id, out var p) ? p : null;

    public int LoadRank(string owner) => _plugins.TryGetValue(owner, out var p) ? p.LoadRank : int.MaxValue;

    /// <summary>True only while a plugin's module and <c>on_load</c> run.</summary>
    public bool IsLoading(string owner) => _plugins.TryGetValue(owner, out var p) && p.Loading;

    /// <summary>Owners that are not plugins (the core itself) are always active.</summary>
    public bool IsActive(string owner) => !_plugins.TryGetValue(owner, out var p) || p.Active;

    /// <summary>True only for a plugin this manager loaded and that is running now.</summary>
    public bool IsRunning(string id) => _plugins.TryGetValue(id, out var p) && p.State == PluginState.Loaded && p.Active;

    public void DiscoverAndLoad()
    {
        Directory.CreateDirectory(_paths.Plugins);
        var fresh = new List<PluginInfo>();
        foreach (var dir in Directory.GetDirectories(_paths.Plugins).OrderBy(d => d, StringComparer.Ordinal))
        {
            var id = Path.GetFileName(dir);
            if (_plugins.ContainsKey(id)) { continue; }
            var info = new PluginInfo(id, dir);
            _plugins[id] = info;
            ReadManifest(info);
            fresh.Add(info);
        }
        // What each plugin needs is worked out once, at launch, from the cache when its source is unchanged.
        foreach (var p in fresh.Where(p => p.Manifest != null)) { NeedsOf(p, save: false); }
        SaveNeeds();
        LoadSet(fresh.Select(p => p.Id).ToList());
    }

    private void ReadManifest(PluginInfo info)
    {
        // Its files may have changed: its needs are looked up again.
        _needs.Remove(info.Id);
        info.Manifest = null;
        var path = Path.Combine(info.Dir, "plugin.yml");
        if (!File.Exists(path)) { Set(info, PluginState.Refused, "no plugin.yml"); return; }
        string yaml;
        try { yaml = File.ReadAllText(path); }
        catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
        {
            Set(info, PluginState.Refused, $"plugin.yml: unreadable ({e.Message})");
            return;
        }
        var r = ManifestParser.Parse(yaml, info.Id);
        if (r.Manifest == null) { Set(info, PluginState.Refused, string.Join("; ", r.Errors)); return; }
        if (!File.Exists(Path.Combine(info.Dir, r.Manifest.Entry)))
        {
            Set(info, PluginState.Refused, $"entry: {r.Manifest.Entry} not found");
            return;
        }
        info.Manifest = r.Manifest;
        Set(info, PluginState.Discovered, "");
    }

    /// <summary>Resolves and loads the given ids (dependencies already loaded count as available).</summary>
    private void LoadSet(IReadOnlyCollection<string> ids)
    {
        var candidates = _plugins.Values
            .Where(p => p.Manifest != null && (p.State == PluginState.Loaded || ids.Contains(p.Id)))
            .Select(p => p.Manifest!).ToList();
        var res = DependencyResolver.Resolve(candidates, _core);
        foreach (var kv in res.Refused.Where(kv => ids.Contains(kv.Key)))
        {
            Set(_plugins[kv.Key], kv.Value.Kind == RefusalKind.CoreVersion ? PluginState.Unavailable : PluginState.Refused,
                kv.Value.Reason);
        }
        foreach (var m in res.Order.Where(m => ids.Contains(m.Id)))
        {
            var p = _plugins[m.Id];
            if (p.State != PluginState.Discovered) { continue; }
            if (_config.Disabled.Contains(m.Id)) { Set(p, PluginState.Disabled, "disabled in config"); continue; }
            var notLoaded = m.Depends.FirstOrDefault(d => Find(d.Id)?.State != PluginState.Loaded);
            if (notLoaded != null) { Set(p, PluginState.Refused, $"depends on {notLoaded.Id}, which did not load"); continue; }
            var states = Features();
            if (states != null && states.All.Any(x => x.State != ProLeak.Core.Drift.FeatureState.Ready))
            {
                var need = PluginRequirements.Check(NeedsOf(p, save: true), KnownRequirement, states);
                if (need != null) { Set(p, PluginState.Unavailable, need.Reason); continue; }
            }
            Load(p);
        }
    }

    private readonly Dictionary<string, IReadOnlyList<(string Need, string Because)>> _needs = new(StringComparer.Ordinal);
    private PluginNeedsCache? _needsCache;
    private string? _apiKey;
    private bool _needsDirty;

    /// <summary>How many times a plugin's source was analysed for its needs (the cache's misses).</summary>
    public int NeedsAnalysed { get; private set; }

    // A plugin's needs: in memory, else from the cache under its source hash and ProLeak's API key,
    // else worked out from its source (proleak._needs) and kept.
    private IReadOnlyList<(string Need, string Because)> NeedsOf(PluginInfo p, bool save)
    {
        if (_needs.TryGetValue(p.Id, out var known)) { return known; }
        _needsCache ??= new PluginNeedsCache(Path.Combine(_paths.Cache, "plugin-needs.json"));
        _apiKey ??= ApiKey();
        string key;
        try { key = PluginNeedsCache.SourceHash(p.Dir) + ":" + _apiKey; }
        catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { return _needs[p.Id] = Array.Empty<(string, string)>(); }
        var needs = _needsCache.Get(p.Id, key);
        if (needs == null)
        {
            needs = Analyse(p);
            NeedsAnalysed++;
            _needsCache.Put(p.Id, key, needs);
            _needsDirty = true;
            if (save) { SaveNeeds(); }
        }
        return _needs[p.Id] = needs;
    }

    private void SaveNeeds()
    {
        if (!_needsDirty || _needsCache == null) { return; }
        _needsCache.Save();
        _needsDirty = false;
    }

    private string ApiKey()
    {
        var key = "";
        _host.Run(() =>
        {
            try
            {
                using var r = _host.Runtime.InvokeMethod("plugin_api_key");
                key = r.As<string>();
            }
            catch (PythonException e) { _log.Log(LogHub.CoreSource, LogLevel.Warning, "plugin needs: ProLeak's API could not be named: " + e.Message); }
        });
        return key;
    }

    // What the plugin's uses and written-out event names need; none when its source cannot be
    // read, in which case loading reports the problem.
    private IReadOnlyList<(string Need, string Because)> Analyse(PluginInfo p)
    {
        string? json = null;
        _host.Run(() =>
        {
            try
            {
                using var r = _host.Runtime.InvokeMethod("plugin_needs", p.Dir.ToPython());
                json = r.As<string>();
            }
            catch (PythonException e) { _log.Log(LogHub.CoreSource, LogLevel.Warning, $"{p.Id}: its imports could not be read: {e.Message}"); }
        });
        if (json == null || ProLeak.Core.Text.JsonTree.Parse(json) is not IReadOnlyList<object?> list) { return Array.Empty<(string, string)>(); }
        return list.OfType<IReadOnlyDictionary<string, object?>>()
            .Select(d => (ProLeak.Core.Text.JsonTree.Str(d, "need") ?? "", ProLeak.Core.Text.JsonTree.Str(d, "because") ?? ""))
            .Where(n => n.Item1.Length > 0).ToList();
    }

    private void Load(PluginInfo p)
    {
        var m = p.Manifest!;
        var module = "proleak_plugins." + p.Id.Replace('.', '_').Replace('-', '_');
        var clash = _plugins.Values.FirstOrDefault(o => o != p && o.State == PluginState.Loaded && o.ModuleName == module);
        if (clash != null) { Set(p, PluginState.Refused, $"module name {module} collides with {clash.Id}"); return; }

        var settings = PluginSettingsStore.Load(_paths.SettingsPath(p.Id), m.Settings);
        foreach (var w in settings.Warnings) { _log.Log(p.Id, LogLevel.Warning, "settings: " + w); }
        p.Settings = settings.Values;
        p.Undeclared = settings.Unknown;
        p.Declared.Clear();
        p.ModuleName = module;
        p.LoadRank = ++_nextRank;
        p.Active = true;
        var budget = _config.BudgetFor(p.Id).LoadMs;
        Exception? failure = null;
        _host.Run(() =>
        {
            using var caller = _host.Caller.Enter(p.Id);
            p.Loading = true;
            try
            {
                _host.Runtime.InvokeMethod("load_plugin", p.Id.ToPython(), module.ToPython(), p.Dir.ToPython(),
                    m.Entry.ToPython(), budget.ToPython()).Dispose();
            }
            catch (Exception e)
            {
                failure = PythonHandler.Translate(p.Id, e);
            }
            finally { p.Loading = false; }
        });
        if (failure != null)
        {
            Cleanup(p);
            Set(p, PluginState.Faulted, "load failed: " + Describe(failure));
            _log.Log(p.Id, LogLevel.Error, Detail(failure));
            return;
        }
        Set(p, PluginState.Loaded, "");
        _log.Log(LogHub.CoreSource, LogLevel.Info, $"loaded {p.Id} {m.Version}");
    }

    // What the entry module's on_timeout hook is told when it ran past its own budget: it is not
    // called again for that.
    private const string TimeoutHook = "on_timeout";

    // A plugin back from a handler that ran past its budget: its entry module's on_timeout hook
    // learns which (a view or a hold the handler started may be one the plugin never kept).
    private void TimedOut(PluginInfo p, string where)
    {
        if (where == TimeoutHook) { return; }
        var budget = _config.BudgetFor(p.Id).StopMs;
        _host.Run(() =>
        {
            using var caller = _host.Caller.Enter(p.Id);
            try { _host.Runtime.InvokeMethod("timed_out", p.Id.ToPython(), budget.ToPython(), where.ToPython()).Dispose(); }
            catch (Exception e) { OnHandlerException(p.Id, TimeoutHook, PythonHandler.Translate(p.Id, e)); }
        });
    }

    /// <summary>What <c>on_unload(reason)</c> is told: why the plugin unloads.</summary>
    public static class Why
    {
        public const string Disabled = "disabled";
        public const string Reload = "reload";
        public const string Update = "update";
        public const string Uninstall = "uninstall";
        public const string Dependency = "dependency";
        public const string Fault = "fault";
        public const string Quit = "quit";
    }

    private void Unload(PluginInfo p, PluginState after, string reason, string why)
    {
        if (p.State != PluginState.Loaded) { Set(p, after, reason); return; }
        foreach (var dep in DependentsLoaded(p.Id))
        {
            Unload(_plugins[dep], PluginState.Disabled, $"{p.Id} was unloaded", Why.Dependency);
        }
        p.Active = false;
        var budget = _config.BudgetFor(p.Id).LoadMs;
        _host.Run(() =>
        {
            using var caller = _host.Caller.Enter(p.Id);
            try { _host.Runtime.InvokeMethod("unload_plugin", p.Id.ToPython(), budget.ToPython(), why.ToPython()).Dispose(); }
            catch (Exception e) { _log.Log(p.Id, LogLevel.Error, "on_unload: " + Detail(PythonHandler.Translate(p.Id, e))); }
        });
        Cleanup(p);
        Set(p, after, reason);
        _faults.Reset(p.Id);
        _overruns.Reset(p.Id);
        _slow.Reset(p.Id);
    }

    private void Cleanup(PluginInfo p)
    {
        p.Active = false;
        foreach (var (kind, error) in _owners.ReleaseAll(p.Id))
        {
            _log.Log(p.Id, LogLevel.Warning, $"releasing {kind} failed: {Describe(error)}");
        }
        _host.Run(() =>
        {
            try { _host.Runtime.InvokeMethod("purge_plugin", p.Id.ToPython()).Dispose(); }
            catch (Exception e) { _log.Log(p.Id, LogLevel.Error, "purge: " + Detail(PythonHandler.Translate(p.Id, e))); }
        });
    }

    private IReadOnlyList<string> DependentsLoaded(string id) =>
        DependencyResolver.DependentsOf(id, _plugins.Values.Where(p => p.State == PluginState.Loaded).Select(p => p.Manifest!))
            .ToList();

    public void Request(PluginRequestKind kind, string id, string reason = "") => _requests.Enqueue((kind, id, reason));

    /// <summary>Dev mode: queue a reload for each changed plugin the user has not disabled,
    /// so a plugin that faulted or was refused comes back once its files are fixed.</summary>
    public void ReloadChanged(IEnumerable<string> ids)
    {
        foreach (var id in ids)
        {
            var p = Find(id);
            if (p != null && p.State != PluginState.Disabled) { Request(PluginRequestKind.Reload, id, "files changed"); }
        }
    }

    /// <summary>Queues a file swap for <paramref name="id"/>, applied at the frame boundary (see <see cref="IPluginHost"/>).</summary>
    public void Replace(string id, Action swap, Action rollback, Action<string?> done) =>
        _replacements.Enqueue((id, swap, rollback, done));

    public void Remove(string id, Action delete, Action<string?> done) => _removals.Enqueue((id, delete, done));

    /// <summary>Applies queued requests. Main thread, outside any dispatch (the frame boundary).</summary>
    public void ProcessRequests()
    {
        var n = _requests.Count;
        while (n-- > 0 && _requests.TryDequeue(out var r))
        {
            if (!_plugins.TryGetValue(r.Id, out var p)) { continue; }
            switch (r.Kind)
            {
                case PluginRequestKind.Fault:
                    Unload(p, PluginState.Faulted, r.Reason, Why.Fault);
                    break;
                case PluginRequestKind.Resume:
                    if (p.State == PluginState.Loaded)
                    {
                        p.Active = true;
                        TimedOut(p, r.Reason);
                    }
                    break;
                case PluginRequestKind.Unload:
                    Unload(p, PluginState.Disabled, r.Reason.Length > 0 ? r.Reason : "unloaded", Why.Disabled);
                    break;
                case PluginRequestKind.Disable:
                    _config.Disabled.Add(p.Id);
                    _config.Save(_paths.CoreConfigPath);
                    Unload(p, PluginState.Disabled, "disabled", Why.Disabled);
                    break;
                case PluginRequestKind.Enable:
                    _config.Disabled.Remove(p.Id);
                    _config.Save(_paths.CoreConfigPath);
                    ReadManifest(p);
                    LoadSet(new[] { p.Id });
                    break;
                case PluginRequestKind.Reload:
                    var dependents = DependentsLoaded(p.Id);
                    Unload(p, PluginState.Discovered, "", Why.Reload);
                    ReadManifest(p);
                    foreach (var d in dependents) { ReadManifest(_plugins[d]); }
                    LoadSet(new[] { p.Id }.Concat(dependents).ToList());
                    break;
            }
        }
        while (_replacements.TryDequeue(out var r))
        {
            var result = ApplyReplacement(r.Id, r.Swap, r.Rollback);
            try
            {
                r.Done(result);
            }
            catch (Exception e)
            {
                _log.Log(LogHub.CoreSource, LogLevel.Error, $"{r.Id}: after replacing its files: {e}");
            }
        }
        while (_removals.TryDequeue(out var r))
        {
            var result = ApplyRemoval(r.Id, r.Delete);
            try
            {
                r.Done(result);
            }
            catch (Exception e)
            {
                _log.Log(LogHub.CoreSource, LogLevel.Error, $"{r.Id}: after removing its files: {e}");
            }
        }
    }

    // Swaps the files of one plugin and loads them; puts the old files back when they do not load.
    private string? ApplyReplacement(string id, Action swap, Action rollback)
    {
        var existed = _plugins.TryGetValue(id, out var found);
        var p = found ?? new PluginInfo(id, Path.Combine(_paths.Plugins, id));
        var dependents = existed ? DependentsLoaded(id) : Array.Empty<string>();
        if (existed) { Unload(p, PluginState.Discovered, "", Why.Update); }
        else
        {
            _plugins[id] = p;
            // A plugin installed anew starts enabled, whatever an earlier copy was set to.
            Enable(id);
        }
        string? reason = null;
        try
        {
            swap();
        }
        catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
        {
            reason = "could not move the new files in: " + e.Message;
        }
        if (reason == null)
        {
            ReadManifest(p);
            foreach (var d in dependents) { ReadManifest(_plugins[d]); }
            LoadSet(new[] { id }.Concat(dependents).ToList());
            if (p.State == PluginState.Loaded || p.State == PluginState.Disabled)
            {
                foreach (var d in dependents.Select(d => _plugins[d]).Where(d => d.State != PluginState.Loaded))
                {
                    _log.Log(LogHub.CoreSource, LogLevel.Warning, $"{d.Id} did not load after {id} was replaced: {d.Reason}");
                }
                return null;
            }
            reason = p.Reason;
            foreach (var d in DependentsLoaded(id)) { Unload(_plugins[d], PluginState.Discovered, "", Why.Dependency); }
            Unload(p, PluginState.Discovered, "", Why.Update);
        }
        try
        {
            rollback();
        }
        catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
        {
            _log.Log(LogHub.CoreSource, LogLevel.Error, $"{id}: could not restore the previous files: {e.Message}");
        }
        if (existed)
        {
            ReadManifest(p);
            foreach (var d in dependents) { ReadManifest(_plugins[d]); }
            LoadSet(new[] { id }.Concat(dependents).ToList());
        }
        else
        {
            Set(p, PluginState.Refused, reason);
            _plugins.Remove(id);
        }
        return reason;
    }

    // Unloads a plugin and what depends on it, and deletes its files; it keeps them, loaded again, when they cannot go.
    private string? ApplyRemoval(string id, Action delete)
    {
        var dependents = _plugins.ContainsKey(id) ? DependentsLoaded(id) : Array.Empty<string>();
        foreach (var d in dependents) { Unload(_plugins[d], PluginState.Disabled, $"{id} was uninstalled", Why.Dependency); }
        if (_plugins.TryGetValue(id, out var p)) { Unload(p, PluginState.Discovered, "", Why.Uninstall); }
        try
        {
            delete();
        }
        catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
        {
            if (p != null)
            {
                ReadManifest(p);
                LoadSet(new[] { id });
            }
            return "could not remove its files: " + e.Message;
        }
        _plugins.Remove(id);
        Enable(id);
        return null;
    }

    // Forgets that a plugin was disabled: one installed or uninstalled starts from its default.
    private void Enable(string id)
    {
        if (_config.Disabled.Remove(id)) { _config.Save(_paths.CoreConfigPath); }
    }

    public void UnloadAll()
    {
        foreach (var p in Plugins.Where(p => p.State == PluginState.Loaded).Reverse().ToList())
        {
            Unload(p, PluginState.Disabled, "game closing", Why.Quit);
        }
    }

    public void OnHandlerException(string owner, string eventName, Exception error)
    {
        HandlerFaulted?.Invoke(owner, eventName, error);
        if (error is PluginTimeoutException { ByCaller: true })
        {
            // The caller is charged. The interrupt still cut this code short, so it gets its on_timeout.
            _log.Log(owner, LogLevel.Info, $"{eventName}: stopped, its caller ran past its time budget");
            if (_plugins.TryGetValue(owner, out var p) && p.State == PluginState.Loaded) { Request(PluginRequestKind.Resume, owner, eventName); }
            return;
        }
        Charge(owner, eventName, Detail(error), error is PluginTimeoutException, Describe(error));
    }

    public void ReportError(string owner, string where, string traceback, bool isTimeout)
    {
        ErrorReported?.Invoke(owner, where, traceback, isTimeout);
        var lines = traceback.TrimEnd().Split('\n');
        Charge(owner, where, traceback, isTimeout, lines[lines.Length - 1]);
    }

    /// <summary>
    /// A handler's call returned after <paramref name="ms"/>. A slow one is logged. A plugin whose
    /// slow calls fill half of the last 10 s is unloaded.
    /// </summary>
    public void CallTook(string owner, string what, double ms)
    {
        var limit = _config.BudgetFor(owner).HandlerMs;
        if (ms <= limit) { return; }
        var (tell, tooSlow) = _slow.Record(owner, TimeSpan.FromMilliseconds(ms));
        if (tell) { _log.Log(owner, LogLevel.Warning, $"{what} took {ms:0} ms, past {limit} ms (the next 10 s of slow calls are not logged)"); }
        if (!tooSlow || !_plugins.TryGetValue(owner, out var p) || p.State != PluginState.Loaded || !p.Active) { return; }
        p.Active = false;
        Request(PluginRequestKind.Fault, owner, $"its slow calls took half of the last {SlowCalls.Window.TotalSeconds:0} s; last: {what}, {ms:0} ms");
    }

    private void Charge(string owner, string where, string detail, bool timeout, string summary)
    {
        _log.Log(owner, LogLevel.Error, $"{where}: {detail}");
        if (!_plugins.TryGetValue(owner, out var p) || p.State != PluginState.Loaded) { return; }
        if (timeout)
        {
            // Out for the rest of the frame either way: no second stall before the boundary.
            p.Active = false;
            if (_overruns.Record(owner)) { Request(PluginRequestKind.Fault, owner, $"{where} ran past its time budget {Overruns} times within 10 s"); }
            else { Request(PluginRequestKind.Resume, owner, where); }
        }
        else if (_faults.Record(owner))
        {
            p.Active = false;
            Request(PluginRequestKind.Fault, owner, $"5 errors within 10 s; last in {where}: {summary}");
        }
    }

    /// <summary>Every known plugin in the shape the Mods menu reads.</summary>
    public IReadOnlyList<IDictionary<string, object?>> PluginList() =>
        Plugins.Select(p =>
        {
            var d = new Dictionary<string, object?>
            {
                ["id"] = p.Id, ["state"] = p.State.ToString(), ["reason"] = p.Reason,
            };
            if (p.Manifest is { } m)
            {
                d["name"] = m.Name;
                d["version"] = m.Version.ToString();
                d["author"] = m.Author;
                d["description"] = m.Description;
                d["icon_path"] = PluginIcon.File(p.Dir, m.Icon);
                d["settings"] = SettingSpecs(p.Id).Select<SettingSpec, object?>(s => new Dictionary<string, object?>
                {
                    ["key"] = s.Key, ["type"] = s.Type.ToString(), ["label"] = s.Label, ["subtitle"] = s.Subtitle, ["help"] = s.Help, ["default"] = s.Default,
                    ["min"] = s.Min, ["max"] = s.Max, ["values"] = s.Values.ToList(),
                }).ToList();
                d["values"] = new Dictionary<string, object?>(p.Settings);
            }
            IDictionary<string, object?> row = d;
            return row;
        }).ToList();

    /// <summary>The settings of plugin <paramref name="id"/>: those in plugin.yml, then those declared from its code.</summary>
    public IReadOnlyList<SettingSpec> SettingSpecs(string id)
    {
        var p = Find(id);
        if (p?.Manifest == null) { return Array.Empty<SettingSpec>(); }
        return p.Declared.Count == 0 ? p.Manifest.Settings : p.Manifest.Settings.Concat(p.Declared).ToList();
    }

    /// <summary>Declares a setting from plugin <paramref name="id"/>'s code; see <see cref="PluginSettingsStore.Define"/>.</summary>
    public void DefineSetting(string id, SettingSpec spec)
    {
        var p = Find(id) ?? throw new ArgumentException($"no plugin {id}");
        var warning = PluginSettingsStore.Define(p.Declared, p.Manifest?.Settings ?? Array.Empty<SettingSpec>(), p.Settings, p.Undeclared, spec);
        if (warning != null) { _log.Log(id, LogLevel.Warning, "settings: " + warning); }
    }

    public IDictionary<string, object?> SettingValues(string id) =>
        Find(id)?.Settings ?? new Dictionary<string, object?>();

    public void SaveSettings(string id)
    {
        var p = Find(id);
        if (p != null) { PluginSettingsStore.Save(_paths.SettingsPath(id), p.Settings, p.Undeclared); }
    }

    private void Set(PluginInfo p, PluginState state, string reason)
    {
        p.State = state;
        p.Reason = reason;
        if (state == PluginState.Refused || state == PluginState.Unavailable || state == PluginState.Faulted)
        {
            _log.Log(LogHub.CoreSource, LogLevel.Warning, $"{p.Id}: {state.ToString().ToLowerInvariant()}: {reason}");
        }
        StateChanged?.Invoke(p);
    }

    private static string Describe(Exception e) => e switch
    {
        PluginTimeoutException => "ran past its time budget",
        PluginErrorException pe => pe.Message.Substring(pe.Owner.Length + 2),
        _ => e.Message,
    };

    private static string Detail(Exception e) => e is PluginErrorException pe ? pe.PythonTraceback : e.ToString();
}
