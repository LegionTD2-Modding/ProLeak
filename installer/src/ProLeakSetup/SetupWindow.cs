using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Platform.Storage;
using ProLeakSetup.Core;

namespace ProLeakSetup;

/// <summary>
/// The installer's one window: ProLeak's animated logo, the game's folder (found through Steam, or
/// chosen), and what can be done there. Without ProLeak it installs ProLeak's latest release with
/// the BepInEx that release pins, both downloaded and checked; with ProLeak it updates it when a
/// newer release is out, or removes it. The Store package also carries a release, installed when
/// GitHub cannot be reached. On Linux it sets the launch option Proton needs in Steam, which it
/// can only do while Steam is closed; otherwise it ends with that step for the player.
/// </summary>
internal sealed class SetupWindow : Window
{

    private readonly Payload? _carried = Payload.In(Path.Combine(AppContext.BaseDirectory, "payload"));
    private readonly Image _logo = new() { Width = 360, Height = 130, Stretch = Stretch.Uniform };
    private readonly LogoPlayer _player;
    private readonly TextBlock _folder = new() { TextWrapping = TextWrapping.Wrap };
    private readonly TextBlock _state = new() { TextWrapping = TextWrapping.Wrap, FontWeight = FontWeight.SemiBold };
    private readonly TextBlock _status = new() { TextWrapping = TextWrapping.Wrap };
    // The launch option that makes Proton load BepInEx's winhttp.dll instead of its own.
    private readonly SelectableTextBlock _launch = new() { Text = SteamLaunchOptions.Wanted, FontFamily = new FontFamily("monospace") };
    private readonly TextBlock _launchSaid = new() { TextWrapping = TextWrapping.Wrap };
    private readonly Button _setLaunch = new() { Content = "Set it in Steam" };
    private readonly StackPanel _linux = new() { Spacing = 4 };
    private readonly Button _main = new();
    private readonly Button _remove = new() { Content = "Remove ProLeak" };
    private readonly Button _change = new() { Content = "Change..." };
    private readonly StackPanel _removing = new() { Orientation = Orientation.Horizontal, Spacing = 8, IsVisible = false };
    private string? _game;
    private string? _latest;
    // Why ProLeak's latest release could not be looked up, once it was tried.
    private string? _lookUpFailed;
    private bool _busy;

    public SetupWindow()
    {
        Title = "ProLeak";
        Width = 460;
        SizeToContent = SizeToContent.Height;
        CanResize = false;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;
        _player = new LogoPlayer(_logo);
        var keep = new Button { Content = "Remove, keep my plugins" };
        var all = new Button { Content = "Remove everything" };
        var cancel = new Button { Content = "Cancel" };
        _removing.Children.AddRange(new Control[] { keep, all, cancel });
        _linux.Children.Add(_launchSaid);
        _linux.Children.Add(_launch);
        _linux.Children.Add(_setLaunch);
        _linux.IsVisible = false;
        var folderRow = new DockPanel();
        DockPanel.SetDock(_change, Dock.Right);
        folderRow.Children.Add(_change);
        folderRow.Children.Add(_folder);
        var buttons = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8 };
        buttons.Children.Add(_main);
        buttons.Children.Add(_remove);
        Content = new StackPanel
        {
            Margin = new Thickness(20), Spacing = 12,
            Children =
            {
                _logo, new TextBlock { Text = "Mods and replays for Legion TD 2.", HorizontalAlignment = HorizontalAlignment.Center },
                folderRow, _state, buttons, _removing, _status, _linux,
            },
        };
        _main.Click += async (_, _) => await Install();
        _remove.Click += (_, _) => _removing.IsVisible = true;
        cancel.Click += (_, _) => _removing.IsVisible = false;
        keep.Click += async (_, _) => await Remove(purge: false);
        all.Click += async (_, _) => await Remove(purge: true);
        _change.Click += async (_, _) => await Choose();
        _setLaunch.Click += (_, _) => SetLaunchOption(retried: true);
        _game = FindGame();
        if (!OperatingSystem.IsWindows() && GameFolder.IsGame(_game) && Setup.Installed(_game!)) { SetLaunchOption(retried: false); }
        Show(null);
        Opened += async (_, _) =>
        {
            using (var gif = typeof(SetupWindow).Assembly.GetManifestResourceStream("Logo.gif"))
            {
                if (gif != null) { await _player.Load(gif); }
            }
            await LookUp();
        };
    }

    private static string? FindGame()
    {
        if (OperatingSystem.IsWindows())
        {
            return GameFolder.Find(Microsoft.Win32.Registry.GetValue(@"HKEY_CURRENT_USER\Software\Valve\Steam", "SteamPath", null) as string);
        }
        return GameFolder.LinuxSteamRoots(Home()).Select(GameFolder.Find).FirstOrDefault(g => g != null);
    }

    private static string Home() => Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);

    private static bool SteamRunning() =>
        Process.GetProcesses().Any(p =>
        {
            try { return p.ProcessName == "steam" || p.ProcessName == "steamwebhelper"; }
            catch (InvalidOperationException) { return false; }
        });

    // Sets the launch option in Steam when it can, and says where things stand.
    private void SetLaunchOption(bool retried)
    {
        SteamLaunchOptions.Outcome outcome;
        try { outcome = SteamLaunchOptions.Apply(Home(), SteamRunning()); }
        catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
        {
            ShowLaunch(SteamLaunchOptions.Outcome.NoEntry, "ProLeak could not set it in Steam (" + e.Message + ").");
            return;
        }
        ShowLaunch(outcome, retried && outcome == SteamLaunchOptions.Outcome.SteamRunning ? "Steam is still open: close it first." : null);
    }

    private void ShowLaunch(SteamLaunchOptions.Outcome outcome, string? why = null)
    {
        var done = outcome == SteamLaunchOptions.Outcome.Set || outcome == SteamLaunchOptions.Outcome.AlreadySet;
        _launchSaid.FontWeight = done ? FontWeight.Normal : FontWeight.Bold;
        _launchSaid.Text = outcome switch
        {
            SteamLaunchOptions.Outcome.Set => "ProLeak added the launch option Proton needs to the game's launch options in Steam.",
            SteamLaunchOptions.Outcome.AlreadySet => "Steam starts the game with the launch option Proton needs to load ProLeak.",
            SteamLaunchOptions.Outcome.SteamRunning => "One step left. Steam is open, so ProLeak cannot set the launch option Proton needs: "
                + "close Steam and press Set it in Steam, or in Steam open Legion TD 2's Properties, General, and set its launch options to:",
            _ => "One step left: in Steam, open Legion TD 2's Properties, General, and set its launch options to:",
        } + (why == null ? "" : "\n" + why);
        _launch.IsVisible = !done;
        _setLaunch.IsVisible = outcome == SteamLaunchOptions.Outcome.SteamRunning;
    }

    private static HttpClient Client() => new() { Timeout = TimeSpan.FromSeconds(120), DefaultRequestHeaders = { { "User-Agent", "ProLeakSetup" } } };

    // ProLeak's latest version, to offer an update.
    private async Task LookUp()
    {
        try
        {
            using var client = Client();
            var tag = LatestRelease.Tag(await client.GetStringAsync(LatestRelease.Api));
            _latest = tag?.Substring(1);
            _lookUpFailed = tag == null ? "GitHub names no ProLeak release" : null;
        }
        catch (Exception e) when (e is HttpRequestException || e is TaskCanceledException)
        {
            _latest = null;
            _lookUpFailed = e.Message;
        }
        Show(null);
    }

    // The window as things stand, with a line saying what just happened.
    private void Show(string? said)
    {
        var found = GameFolder.IsGame(_game);
        _folder.Text = found ? "Legion TD 2: " + _game : "Legion TD 2 was not found in Steam. Choose its folder.";
        var installed = found ? Setup.InstalledVersion(_game!) ?? (Setup.Installed(_game!) ? "" : null) : null;
        var offered = _latest ?? _carried?.Version;
        if (installed == null)
        {
            _state.Text = found ? "ProLeak is not installed." : "";
            _main.Content = offered == null ? "Install ProLeak" : $"Install ProLeak {offered}";
            _main.IsEnabled = found && !_busy;
        }
        else
        {
            var newer = offered != null && (installed.Length == 0 || LatestRelease.Newer(offered, installed));
            var known = installed.Length == 0 ? "ProLeak is installed" : $"ProLeak {installed} is installed";
            _state.Text = newer ? $"{known}; {offered} is out." : _latest == null ? $"{known}." : $"{known} and up to date.";
            _main.Content = newer ? $"Update to {offered}" : "Up to date";
            _main.IsEnabled = newer && !_busy;
        }
        // Nothing to install or update to when no release could be found.
        _main.IsVisible = offered != null || installed == null;
        if (said == null && _lookUpFailed != null && _latest == null) { said = "Could not look up ProLeak's latest release: " + _lookUpFailed + "."; }
        _remove.IsVisible = installed != null;
        _remove.IsEnabled = !_busy;
        _change.IsEnabled = !_busy;
        _linux.IsVisible = installed != null && !OperatingSystem.IsWindows();
        if (said != null) { _status.Text = said; }
    }

    private async Task Choose()
    {
        var picked = await StorageProvider.OpenFolderPickerAsync(new FolderPickerOpenOptions { Title = "Choose the Legion TD 2 folder (the one that holds Legion TD 2.exe)" });
        var path = picked.FirstOrDefault()?.TryGetLocalPath();
        if (path == null) { return; }
        if (!GameFolder.IsGame(path))
        {
            Show("That folder does not hold Legion TD 2.exe.");
            return;
        }
        _game = path;
        Show("");
    }

    private static bool GameRunning() =>
        Process.GetProcesses().Any(p =>
        {
            try { return p.ProcessName.StartsWith("Legion TD 2", StringComparison.OrdinalIgnoreCase); }
            catch (InvalidOperationException) { return false; }
        });

    // Installs (or updates to) ProLeak's latest release; offline, the one the Store package carries.
    private async Task Install()
    {
        if (GameRunning())
        {
            Show("Close Legion TD 2 first.");
            return;
        }
        Busy(true, "Downloading ProLeak...");
        var dir = Path.Combine(Path.GetTempPath(), "ProLeakSetup-" + Guid.NewGuid().ToString("N"));
        string said;
        try
        {
            Payload payload;
            try
            {
                using var client = Client();
                payload = await Online.Latest(url => client.GetByteArrayAsync(url), dir);
            }
            catch (Exception e) when ((e is HttpRequestException || e is TaskCanceledException) && _carried != null)
            {
                payload = _carried;
            }
            _status.Text = $"Installing ProLeak {payload.Version}...";
            var game = _game!;
            await Task.Run(() => Setup.Install(game, payload));
            said = $"ProLeak {payload.Version} is installed. Start the game: a Mods entry appears in its main menu.";
            if (!OperatingSystem.IsWindows()) { SetLaunchOption(retried: false); }
        }
        catch (Exception e) when (e is HttpRequestException || e is TaskCanceledException || e is InvalidOperationException || e is IOException
                                  || e is UnauthorizedAccessException || e is InvalidDataException)
        {
            said = "It did not work: " + e.Message;
        }
        finally
        {
            try
            {
                if (Directory.Exists(dir)) { Directory.Delete(dir, true); }
            }
            catch (IOException) { /* a temporary folder the system clears */ }
        }
        Busy(false, said);
    }

    private async Task Remove(bool purge)
    {
        _removing.IsVisible = false;
        if (GameRunning())
        {
            Show("Close Legion TD 2 first.");
            return;
        }
        Busy(true, "Removing ProLeak...");
        string said;
        try
        {
            var game = _game!;
            await Task.Run(() => Setup.Uninstall(game, purge));
            said = purge ? "ProLeak, its plugins and its settings are removed." : "ProLeak is removed; your plugins and settings stay.";
        }
        catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
        {
            said = "It did not work: " + e.Message;
        }
        Busy(false, said);
    }

    private void Busy(bool busy, string said)
    {
        _busy = busy;
        if (busy) { _player.Play(); } else { _player.Stop(); }
        Show(said);
    }
}
