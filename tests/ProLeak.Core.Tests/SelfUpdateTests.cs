using System;
using System.IO;
using System.Linq;
using ProLeak.Core.Distribution;
using Xunit;

namespace ProLeak.Core.Tests;

public class SelfUpdateTests : IDisposable
{
    private readonly string _dir = Path.Combine(Path.GetTempPath(), "proleak-su-" + Guid.NewGuid().ToString("N"));
    private string Game => Path.Combine(_dir, "game");
    private string Staged => Path.Combine(_dir, "game", "ProLeak", "update", "1.2.0");

    public SelfUpdateTests()
    {
        Put(Game, "BepInEx/plugins/ProLeak/ProLeak.Core.dll", "core-old");
        Put(Game, "BepInEx/plugins/ProLeak/YamlDotNet.dll", "yaml");
        Put(Game, "ProLeak/lib/proleak/__init__.py", "init-old");
        Put(Game, "ProLeak/plugins/mine/main.py", "mine");
        Put(Game, "ProLeak/config/proleak.yml", "dev: true");
        Put(Staged, "BepInEx/plugins/ProLeak/ProLeak.Core.dll", "core-new");
        Put(Staged, "BepInEx/plugins/ProLeak/YamlDotNet.dll", "yaml");
        Put(Staged, "ProLeak/lib/proleak/__init__.py", "init-new");
        Put(Staged, "ProLeak/lib/proleak/world.py", "world-new");
        Put(Staged, "ProLeak/plugins/example/main.py", "example");
        Put(Staged, "ProLeak/config/proleak.yml", "dev: false");
        Put(Staged, "install.sh", "sh-new");
        Put(Staged, "BepInEx/core/BepInEx.dll", "not ours");
    }

    public void Dispose() => Directory.Delete(_dir, true);

    private static void Put(string root, string rel, string text)
    {
        var p = Path.Combine(root, rel);
        Directory.CreateDirectory(Path.GetDirectoryName(p)!);
        File.WriteAllText(p, text);
    }

    private string Read(string rel) => File.ReadAllText(Path.Combine(Game, rel));
    private bool Has(string rel) => File.Exists(Path.Combine(Game, rel));

    [Theory]
    [InlineData("BepInEx/plugins/ProLeak/ProLeak.Game.dll", true)]
    [InlineData("ProLeak/lib/proleak/ui.py", true)]
    [InlineData("ProLeak/python/python312.zip", true)]
    [InlineData("install.sh", true)]
    [InlineData("install.ps1", true)]
    [InlineData("ProLeak/plugins/x/main.py", false)]
    [InlineData("ProLeak/config/proleak.yml", false)]
    [InlineData("ProLeak/lib/other/x.py", false)]
    [InlineData("BepInEx/core/BepInEx.dll", false)]
    [InlineData("BepInEx/plugins/Other/x.dll", false)]
    [InlineData("winhttp.dll", false)]
    public void OnlyProLeaksOwnFilesAreManaged(string rel, bool managed) => Assert.Equal(managed, SelfUpdate.Managed(rel));

    [Fact]
    public void PlanListsChangedManagedFiles()
    {
        Assert.Equal(new[]
        {
            "BepInEx/plugins/ProLeak/ProLeak.Core.dll", "ProLeak/lib/proleak/__init__.py", "ProLeak/lib/proleak/world.py", "install.sh",
        }, SelfUpdate.Plan(Staged, Game));
    }

    [Fact]
    public void ApplySwapsFilesAndKeepsOldCopies()
    {
        Assert.Null(SelfUpdate.Apply(SelfUpdate.Plan(Staged, Game), Staged, Game));
        Assert.Equal("core-new", Read("BepInEx/plugins/ProLeak/ProLeak.Core.dll"));
        Assert.Equal("core-old", Read("BepInEx/plugins/ProLeak/ProLeak.Core.dll.old"));
        Assert.Equal("world-new", Read("ProLeak/lib/proleak/world.py"));
        Assert.False(Has("ProLeak/lib/proleak/world.py.old"));
        Assert.Equal("mine", Read("ProLeak/plugins/mine/main.py"));
        Assert.Equal("dev: true", Read("ProLeak/config/proleak.yml"));
        Assert.False(Has("ProLeak/plugins/example/main.py"));
        Assert.False(Has(SelfUpdate.ApplyingMarker));
    }

    [Fact]
    public void AFailureMidApplyRestoresEveryFile()
    {
        var plan = SelfUpdate.Plan(Staged, Game).ToList();
        plan.Insert(2, "ProLeak/lib/proleak/missing.py");
        var error = SelfUpdate.Apply(plan, Staged, Game);
        Assert.Contains("missing from the release", error);
        Assert.Equal("core-old", Read("BepInEx/plugins/ProLeak/ProLeak.Core.dll"));
        Assert.Equal("init-old", Read("ProLeak/lib/proleak/__init__.py"));
        Assert.False(Has("ProLeak/lib/proleak/world.py"));
        Assert.Empty(Directory.GetFiles(Game, "*.old", SearchOption.AllDirectories));
        Assert.False(Has(SelfUpdate.ApplyingMarker));
    }

    [Fact]
    public void CleanupDeletesOldCopiesAndTheUpdateFolder()
    {
        Assert.Null(SelfUpdate.Apply(SelfUpdate.Plan(Staged, Game), Staged, Game));
        Put(Game, "ProLeak/plugins/mine/notes.old", "keep");
        var note = SelfUpdate.CleanupAtStartup(Game);
        Assert.Null(note);
        Assert.Empty(Directory.GetFiles(Path.Combine(Game, "BepInEx"), "*.old", SearchOption.AllDirectories));
        Assert.Empty(Directory.GetFiles(Path.Combine(Game, "ProLeak", "lib"), "*.old", SearchOption.AllDirectories));
        Assert.False(Directory.Exists(Path.Combine(Game, "ProLeak", "update")));
        Assert.Equal("core-new", Read("BepInEx/plugins/ProLeak/ProLeak.Core.dll"));
        Assert.Equal("keep", Read("ProLeak/plugins/mine/notes.old"));
    }

    [Fact]
    public void CleanupRollsBackAnApplyThatNeverFinished()
    {
        var plan = SelfUpdate.Plan(Staged, Game);
        Assert.Null(SelfUpdate.Apply(plan, Staged, Game));
        Put(Game, SelfUpdate.ApplyingMarker, Staged + "\n" + string.Join("\n", plan));
        var note = SelfUpdate.CleanupAtStartup(Game);
        Assert.Contains("interrupted", note);
        Assert.Equal("core-old", Read("BepInEx/plugins/ProLeak/ProLeak.Core.dll"));
        Assert.Equal("init-old", Read("ProLeak/lib/proleak/__init__.py"));
        Assert.False(Has("ProLeak/lib/proleak/world.py"));
        Assert.Equal("yaml", Read("BepInEx/plugins/ProLeak/YamlDotNet.dll"));
        Assert.Empty(Directory.GetFiles(Game, "*.old", SearchOption.AllDirectories));
        Assert.Empty(Directory.GetFiles(Game, "*.discard", SearchOption.AllDirectories));
        Assert.False(Directory.Exists(Path.Combine(Game, "ProLeak", "update")));
    }

    [Fact]
    public void CleanupLeavesFilesTheInterruptedApplyNeverReached()
    {
        var plan = SelfUpdate.Plan(Staged, Game);
        var core = Path.Combine(Game, "BepInEx", "plugins", "ProLeak", "ProLeak.Core.dll");
        File.Move(core, core + ".old");
        File.Move(Path.Combine(Staged, "BepInEx", "plugins", "ProLeak", "ProLeak.Core.dll"), core);
        Put(Game, SelfUpdate.ApplyingMarker, Staged + "\n" + string.Join("\n", plan));
        Assert.Contains("interrupted", SelfUpdate.CleanupAtStartup(Game));
        Assert.Equal("core-old", Read("BepInEx/plugins/ProLeak/ProLeak.Core.dll"));
        Assert.Equal("init-old", Read("ProLeak/lib/proleak/__init__.py"));
        Assert.False(Has("install.sh"));
    }

    [Fact]
    public void CleanupRestoresAFileRenamedJustBeforeTheCrash()
    {
        var plan = SelfUpdate.Plan(Staged, Game);
        var core = Path.Combine(Game, "BepInEx", "plugins", "ProLeak", "ProLeak.Core.dll");
        File.Move(core, core + ".old");
        Put(Game, SelfUpdate.ApplyingMarker, Staged + "\n" + string.Join("\n", plan));
        SelfUpdate.CleanupAtStartup(Game);
        Assert.Equal("core-old", Read("BepInEx/plugins/ProLeak/ProLeak.Core.dll"));
    }

    [Fact]
    public void CleanupWithNothingToDoIsQuiet() => Assert.Null(SelfUpdate.CleanupAtStartup(Game));
}
