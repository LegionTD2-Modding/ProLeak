using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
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
    private string? _game;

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
        layout.Controls.Add(new Label
        {
            AutoSize = true, MaximumSize = new Size(420, 0), Font = new Font(Font.FontFamily, 12f, FontStyle.Bold),
            Text = _payload == null ? "ProLeak" : $"ProLeak {_payload.Version}",
        });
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
        _install.Click += async (_, _) => await Run(() => Setup.Install(_game!, _payload!),
            $"ProLeak {_payload?.Version} is installed. Start the game: a Mods entry appears in its main menu.");
        _remove.Click += async (_, _) =>
        {
            var purge = MessageBox.Show(this, "Also delete your ProLeak plugins and settings?", "Remove ProLeak", MessageBoxButtons.YesNoCancel);
            if (purge == DialogResult.Cancel) { return; }
            await Run(() => Setup.Uninstall(_game!, purge == DialogResult.Yes), "ProLeak is removed.");
        };
        _game = GameFolder.Find(Registry.GetValue(@"HKEY_CURRENT_USER\Software\Valve\Steam", "SteamPath", null) as string);
        ShowState(null);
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
