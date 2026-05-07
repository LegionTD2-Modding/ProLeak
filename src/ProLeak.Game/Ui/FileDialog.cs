using System;
using System.Runtime.InteropServices;
using System.Threading;

namespace ProLeak.Game.Ui;

/// <summary>
/// The system's "Save as", "Open" and folder dialogs (Windows' common dialogs, Wine's under
/// Proton), as a browser asks where a download goes or which file to upload. Each runs on a thread
/// of its own, owned by the game's window, so the game keeps drawing while the player chooses.
/// </summary>
internal static class FileDialog
{
    // The longest path the dialog returns, in characters.
    private const int MaxPath = 1024;

    private const int OverwritePrompt = 0x2;
    private const int NoChangeDir = 0x8;
    private const int PathMustExist = 0x800;
    private const int FileMustExist = 0x1000;
    private const int Explorer = 0x80000;

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct OpenFileName
    {
        public int lStructSize;
        public IntPtr hwndOwner;
        public IntPtr hInstance;
        public string lpstrFilter;
        public IntPtr lpstrCustomFilter;
        public int nMaxCustFilter;
        public int nFilterIndex;
        public IntPtr lpstrFile;
        public int nMaxFile;
        public IntPtr lpstrFileTitle;
        public int nMaxFileTitle;
        public string? lpstrInitialDir;
        public string lpstrTitle;
        public int Flags;
        public short nFileOffset;
        public short nFileExtension;
        public string lpstrDefExt;
        public IntPtr lCustData;
        public IntPtr lpfnHook;
        public IntPtr lpTemplateName;
        public IntPtr pvReserved;
        public int dwReserved;
        public int FlagsEx;
    }

    [DllImport("comdlg32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern bool GetSaveFileNameW(ref OpenFileName ofn);

    [DllImport("comdlg32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern bool GetOpenFileNameW(ref OpenFileName ofn);

    [DllImport("comdlg32.dll")]
    private static extern int CommDlgExtendedError();

    // The folder dialog: folders of the file system only, in its newer, resizable form.
    private const uint OnlyFolders = 0x1;
    private const uint NewStyle = 0x40;

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct BrowseInfo
    {
        public IntPtr hwndOwner;
        public IntPtr pidlRoot;
        public IntPtr pszDisplayName;
        public string lpszTitle;
        public uint ulFlags;
        public IntPtr lpfn;
        public IntPtr lParam;
        public int iImage;
    }

    [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
    private static extern IntPtr SHBrowseForFolderW(ref BrowseInfo info);

    [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
    private static extern bool SHGetPathFromIDListW(IntPtr pidl, IntPtr path);

    [DllImport("ole32.dll")]
    private static extern void CoTaskMemFree(IntPtr pointer);

    [DllImport("ole32.dll")]
    private static extern int CoInitializeEx(IntPtr reserved, uint mode);

    [DllImport("user32.dll")]
    private static extern IntPtr GetActiveWindow();

    /// <summary>
    /// Main thread. Opens the "Save as" dialog for a file named <paramref name="suggested"/>, of
    /// the type <paramref name="filter"/> describes, with the extension <paramref name="extension"/>.
    /// <paramref name="chosen"/> gets the path, or null when the player cancelled; <paramref name="failed"/>
    /// gets why the dialog could not open. Both are called on the dialog's thread.
    /// </summary>
    public static void Save(string title, string suggested, string filter, string extension, Action<string?> chosen, Action<string> failed) =>
        Ask(title, suggested, filter, extension, save: true, chosen, failed);

    /// <summary>Main thread. Opens the "Open" dialog for an existing file of the type <paramref name="filter"/> describes; as <see cref="Save"/>.</summary>
    public static void Open(string title, string filter, string extension, Action<string?> chosen, Action<string> failed) =>
        Ask(title, "", filter, extension, save: false, chosen, failed);

    /// <summary>Main thread. Opens the folder dialog; as <see cref="Save"/>, with the folder chosen.</summary>
    public static void Folder(string title, Action<string?> chosen, Action<string> failed) =>
        OnOwnThread(owner => chosen(RunFolder(owner, title)), failed);

    private static void Ask(string title, string suggested, string filter, string extension, bool save, Action<string?> chosen, Action<string> failed) =>
        OnOwnThread(owner => chosen(Run(owner, title, suggested, filter, extension, save)), failed);

    private static void OnOwnThread(Action<IntPtr> run, Action<string> failed)
    {
        var owner = IntPtr.Zero;
        try { owner = GetActiveWindow(); }
        catch (Exception) { owner = IntPtr.Zero; }
        var thread = new Thread(() =>
        {
            // An exception left on this thread would end the game.
            try { run(owner); }
            catch (Exception e) { failed($"{e.GetType().Name}: {e.Message}"); }
        })
        { IsBackground = true, Name = "ProLeak file dialog" };
        try { thread.SetApartmentState(ApartmentState.STA); }
        catch (Exception) { /* a runtime without apartments runs the dialog all the same */ }
        thread.Start();
    }

    private static string? RunFolder(IntPtr owner, string title)
    {
        // The folder dialog needs COM on its thread, single-threaded.
        CoInitializeEx(IntPtr.Zero, 0x2);
        var info = new BrowseInfo { hwndOwner = owner, lpszTitle = title, ulFlags = OnlyFolders | NewStyle };
        var pidl = SHBrowseForFolderW(ref info);
        if (pidl == IntPtr.Zero) { return null; }
        var buffer = Marshal.AllocHGlobal(MaxPath * 2);
        try { return SHGetPathFromIDListW(pidl, buffer) ? Marshal.PtrToStringUni(buffer) : null; }
        finally
        {
            Marshal.FreeHGlobal(buffer);
            CoTaskMemFree(pidl);
        }
    }

    private static string? Run(IntPtr owner, string title, string suggested, string filter, string extension, bool save)
    {
        var buffer = Marshal.AllocHGlobal(MaxPath * 2);
        try
        {
            var initial = (suggested.Length < MaxPath ? suggested : suggested.Substring(0, MaxPath - 1)) + "\0";
            Marshal.Copy(initial.ToCharArray(), 0, buffer, initial.Length);
            var ofn = new OpenFileName
            {
                lStructSize = Marshal.SizeOf(typeof(OpenFileName)),
                hwndOwner = owner,
                lpstrFilter = filter + "\0*." + extension + "\0\0",
                nFilterIndex = 1,
                lpstrFile = buffer,
                nMaxFile = MaxPath,
                lpstrTitle = title,
                Flags = (save ? OverwritePrompt : FileMustExist) | NoChangeDir | PathMustExist | Explorer,
                lpstrDefExt = extension,
            };
            if (save ? GetSaveFileNameW(ref ofn) : GetOpenFileNameW(ref ofn)) { return Marshal.PtrToStringUni(buffer); }
            var error = CommDlgExtendedError();
            if (error != 0) { throw new InvalidOperationException($"the {(save ? "save" : "open")} dialog failed (error {error})"); }
            return null;
        }
        finally { Marshal.FreeHGlobal(buffer); }
    }
}
