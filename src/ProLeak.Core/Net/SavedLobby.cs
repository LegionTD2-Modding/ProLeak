using System;
using System.Globalization;
using System.IO;

namespace ProLeak.Core.Net;

/// <summary>
/// The friends lobby a player joined, kept in a file so that after a restart they go back into it
/// and can rejoin their friend's game. Leaving the lobby forgets it.
/// </summary>
public sealed class SavedLobby
{
    private readonly string _path;

    public SavedLobby(string path) => _path = path;

    /// <summary>The lobby's Steam id, or null when none is kept or the file holds no id.</summary>
    public ulong? Read()
    {
        try
        {
            if (!File.Exists(_path)) { return null; }
            return ulong.TryParse(File.ReadAllText(_path).Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out var id) && id != 0 ? id : null;
        }
        catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { return null; }
    }

    /// <summary>Keeps <paramref name="lobby"/>, or forgets the lobby kept with null.</summary>
    public void Write(ulong? lobby)
    {
        try
        {
            if (lobby is not { } id)
            {
                if (File.Exists(_path)) { File.Delete(_path); }
                return;
            }
            Directory.CreateDirectory(Path.GetDirectoryName(_path)!);
            File.WriteAllText(_path, id.ToString(CultureInfo.InvariantCulture));
        }
        catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
        {
            // Kept for this start only.
        }
    }
}
