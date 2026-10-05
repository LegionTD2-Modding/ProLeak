using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Net.Http;
using System.Threading.Tasks;
using System.Windows.Forms;
using Microsoft.Win32;
using ProLeakSetup.Core;

namespace ProLeakSetup;

/// <summary>
/// The installer's one window: the game's folder (found through Steam, or chosen), the ProLeak
/// version it installs, and Install (or Update) and Remove. It installs ProLeak's latest release,
/// downloaded when newer than the one it carries, and the one it carries when GitHub cannot be
/// reached.
/// </summary>
internal sealed class SetupForm : Form
{
    private readonly Payload? _payload = Payload.In(Path.Combine(AppContext.BaseDirectory, "payload"));
    private readonly Label _folder = new() { AutoSize = true, MaximumSize = new Size(420, 0) };
    private readonly Label _status = new() { AutoSize = true, MaximumSize = new Size(420, 0) };
    private readonly Button _install = new() { AutoSize = true };
    private readonly Button _remove = new() { AutoSize = true, Text = "Remove ProLeak" };
    private readonly Button _change = new() { AutoSize = true, Text = "Change..." };
    private readonly Label _version = new() { AutoSize = true, MaximumSize = new Size(420, 0) };
    private string? _game;
    // ProLeak's latest release, when newer than the one carried.
    private string? _latestTag;
    // The largest ProLeak release the installer downloads, in bytes.
    private const long MostReleaseBytes = 256L * 1024 * 1024;

    public SetupForm()
    {
        Text = "ProLeak";
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        StartPosition = FormStartPosition.CenterScreen;
        AutoSize = true;
        AutoSizeMode = AutoSizeMode.GrowAndShrink;
        Padding = new Padding(16);
        var layout = new FlowLayoutPanel { FlowDirection = FlowDirection.TopDown, AutoSize = true, WrapContents = false };
        using (var logo = typeof(SetupForm).Assembly.GetManifestResourceStream("Logo.png"))
        {
            if (logo != null) { layout.Controls.Add(new PictureBox { Image = Image.FromStream(logo), SizeMode = PictureBoxSizeMode.Zoom, Size = new Size(96, 96) }); }
        }
        _version.Font = new Font(Font.FontFamily, 12f, FontStyle.Bold);
        _version.Text = _payload == null ? "ProLeak" : $"ProLeak {_payload.Version}";
        layout.Controls.Add(_version);
        layout.Controls.Add(new Label { AutoSize = true, MaximumSize = new Size(420, 0), Text = "Mods and replays for Legion TD 2." });
        var folderRow = new FlowLayoutPanel { AutoSize = true, WrapContents = false };
        folderRow.Controls.Add(_folder);
        folderRow.Controls.Add(_change);
        layout.Controls.Add(folderRow);
        var buttons = new FlowLayoutPanel { AutoSize = true, WrapContents = false };
        buttons.Controls.Add(_install);
        buttons.Controls.Add(_remove);
        layout.Controls.Add(buttons);
        layout.Controls.Add(_status);
        Controls.Add(layout);
        _change.Click += (_, _) => Choose();
        _install.Click += async (_, _) => await Install();
        _remove.Click += async (_, _) =>
        {
            var purge = MessageBox.Show(this, "Also delete your ProLeak plugins and settings?", "Remove ProLeak", MessageBoxButtons.YesNoCancel);
            if (purge == DialogResult.Cancel) { return; }
            await Run(() => Setup.Uninstall(_game!, purge == DialogResult.Yes), "ProLeak is removed.");
        };
        _game = GameFolder.Find(Registry.GetValue(@"HKEY_CURRENT_USER\Software\Valve\Steam", "SteamPath", null) as string);
        ShowState(null);
        Shown += async (_, _) => await LookUpLatest();
    }

    private static HttpClient Client() =>
        new(new HttpClientHandler { AllowAutoRedirect = true }) { Timeout = TimeSpan.FromSeconds(60), DefaultRequestHeaders = { { "User-Agent", "ProLeakSetup" } } };

    // ProLeak's latest release: shown, and installed, when newer than the one carried.
    private async Task LookUpLatest()
    {
        if (_payload == null) { return; }
        try
        {
            using var client = Client();
            var tag = LatestRelease.Tag(await client.GetStringAsync(LatestRelease.Api));
            if (tag == null || !LatestRelease.Newer(tag.Substring(1), _payload.Version)) { return; }
            _latestTag = tag;
            _version.Text = $"ProLeak {tag.Substring(1)}";
        }
        catch (Exception e) when (e is HttpRequestException || e is TaskCanceledException)
        {
            // Offline: the carried release installs.
        }
    }

    // Installs the latest release when newer (downloaded and checked against its SHA256SUMS), else the one carried.
    private async Task Install()
    {
        var payload = _payload!;
        string? downloaded = null;
        if (_latestTag is { } tag)
        {
            ShowState($"Downloading ProLeak {tag.Substring(1)}...");
            try
            {
                payload = await Download(tag, payload);
                downloaded = Path.GetDirectoryName(payload.ProLeakZip);
            }
            catch (Exception e) when (e is HttpRequestException || e is TaskCanceledException || e is IOException || e is InvalidOperationException)
            {
                payload = _payload!;
                ShowState($"ProLeak {tag.Substring(1)} could not be downloaded ({e.Message}); installing {payload.Version}.");
            }
        }
        try
        {
            await Run(() => Setup.Install(_game!, payload), $"ProLeak {payload.Version} is installed. Start the game: a Mods entry appears in its main menu.");
        }
        finally
        {
            if (downloaded != null && Directory.Exists(downloaded)) { Directory.Delete(downloaded, true); }
        }
    }

    private static async Task<Payload> Download(string tag, Payload carried)
    {
        var version = tag.Substring(1);
        var name = $"ProLeak_{version}.zip";
        using var client = Client();
        var sum = LatestRelease.Sum(await client.GetStringAsync(LatestRelease.Download(tag, "SHA256SUMS")), name)
            ?? throw new InvalidOperationException($"SHA256SUMS of {tag} has no {name}");
        var dir = Path.Combine(Path.GetTempPath(), "ProLeakSetup-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        var zip = Path.Combine(dir, name);
        using (var response = await client.GetAsync(LatestRelease.Download(tag, name), HttpCompletionOption.ResponseHeadersRead))
        {
            response.EnsureSuccessStatusCode();
            if (response.Content.Headers.ContentLength > MostReleaseBytes) { throw new InvalidOperationException($"{name} is too large"); }
            await using var file = File.Create(zip);
            await response.Content.CopyToAsync(file);
        }
        if (new FileInfo(zip).Length > MostReleaseBytes) { throw new InvalidOperationException($"{name} is too large"); }
        // Install checks the sum, as it checks the carried release's.
        return carried.WithRelease(zip, sum, version);
    }

    private void Choose()
    {
        using var dialog = new FolderBrowserDialog { Description = "Choose the Legion TD 2 folder (the one that holds Legion TD 2.exe)" };
        if (dialog.ShowDialog(this) != DialogResult.OK) { return; }
        if (!GameFolder.IsGame(dialog.SelectedPath))
        {
            ShowState("That folder does not hold Legion TD 2.exe.");
            return;
        }
        _game = dialog.SelectedPath;
        ShowState(null);
    }

    // The window as things stand, with a line saying what just happened.
    private void ShowState(string? said)
    {
        var found = GameFolder.IsGame(_game);
        _folder.Text = found ? "Legion TD 2: " + _game : "Legion TD 2 was not found in Steam. Choose its folder.";
        var installed = found && Setup.Installed(_game!);
        _install.Text = installed ? "Update ProLeak" : "Install ProLeak";
        _install.Enabled = found && _payload != null;
        _remove.Enabled = installed;
        _change.Enabled = true;
        _status.Text = said ?? (_payload == null ? "This installer is missing its files; download it again." : "");
    }

    private async Task Run(Action work, string done)
    {
        if (Process.GetProcessesByName("Legion TD 2").Length > 0)
        {
            ShowState("Close Legion TD 2 first.");
            return;
        }
        _install.Enabled = _remove.Enabled = _change.Enabled = false;
        _status.Text = "Working...";
        string said;
        try
        {
            await Task.Run(work);
            said = done;
        }
        catch (Exception e) when (e is InvalidOperationException || e is IOException || e is UnauthorizedAccessException || e is InvalidDataException)
        {
            said = "It did not work: " + e.Message;
        }
        ShowState(said);
    }
}
