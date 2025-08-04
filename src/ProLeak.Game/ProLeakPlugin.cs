using BepInEx;

namespace ProLeak.Game;

[BepInProcess("Legion TD 2.exe")]
[BepInPlugin(Guid, Name, Version)]
public sealed class ProLeakPlugin : BaseUnityPlugin
{
    public const string Guid = "ltd2.proleak";
    public const string Name = "ProLeak";
    public const string Version = "0.1.0";

    private void Awake()
    {
        Logger.LogInfo($"ProLeak {Version} starting");
    }
}
