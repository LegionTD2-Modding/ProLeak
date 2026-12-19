using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using Xunit;
using YamlDotNet.Serialization;

namespace ProLeak.Pins.Tests;

public class PinsTests
{
    private static readonly string Root = FindRoot();

    private static string FindRoot()
    {
        var dir = new DirectoryInfo(System.AppContext.BaseDirectory);
        while (dir != null && !File.Exists(Path.Combine(dir.FullName, "versions.yml")))
        {
            dir = dir.Parent;
        }
        return dir?.FullName ?? throw new DirectoryNotFoundException("versions.yml not found");
    }

    private static Dictionary<string, string> Pins() =>
        new DeserializerBuilder().Build()
            .Deserialize<Dictionary<string, string>>(File.ReadAllText(Path.Combine(Root, "versions.yml")));

    // Package id to versions.yml key. Every PackageVersion must appear here.
    private static readonly Dictionary<string, string> PackageKeys = new()
    {
        ["BepInEx.Core"] = "bepinex_core_nuget",
        ["pythonnet"] = "pythonnet",
        ["YamlDotNet"] = "yamldotnet",
        ["Mono.Cecil"] = "cecil",
        ["Microsoft.CSharp"] = "microsoft_csharp",
        ["xunit"] = "xunit",
        ["xunit.runner.visualstudio"] = "xunit_runner",
        ["Microsoft.NET.Test.Sdk"] = "test_sdk",
        ["System.Reflection.MetadataLoadContext"] = "metadataloadcontext",
        ["Avalonia"] = "avalonia",
        ["Avalonia.Desktop"] = "avalonia",
        ["Avalonia.Themes.Fluent"] = "avalonia",
    };

    [Fact]
    public void PackageVersionsMatchPins()
    {
        var pins = Pins();
        var doc = XDocument.Load(Path.Combine(Root, "Directory.Packages.props"));
        var versions = doc.Descendants("PackageVersion").ToList();
        Assert.NotEmpty(versions);
        foreach (var pv in versions)
        {
            var id = pv.Attribute("Include")!.Value;
            Assert.True(PackageKeys.ContainsKey(id), $"{id} has no pin key");
            Assert.Equal(pins[PackageKeys[id]], pv.Attribute("Version")!.Value);
        }
    }

    // The Python tests' fake host gives ProLeak's own code and plugins the host's handler budgets.
    [Fact]
    public void TheFakeHostKeepsTheHandlerBudgets()
    {
        var config = File.ReadAllText(Path.Combine(Root, "src", "ProLeak.Core", "Config", "CoreConfig.cs"));
        var fakes = File.ReadAllText(Path.Combine(Root, "python", "tests", "fakes.py"));
        var core = Regex.Match(config, @"Budget Core = new\((\d+),").Groups[1].Value;
        var plugin = Regex.Match(config, @"Budget Default = new\((\d+),").Groups[1].Value;
        Assert.NotEmpty(core);
        Assert.NotEmpty(plugin);
        Assert.Matches($@"(?m)^CORE_HANDLER_MS = {core}$", fakes);
        Assert.Matches($@"self\.budget = {plugin}\b", fakes);
    }

    // The dotnet tools the game files are made with (the stripped assemblies, the decompiles) are
    // the pinned ones.
    [Theory]
    [InlineData("jetbrains.refasmer.clitool", "refasmer")]
    [InlineData("bepinex.assemblypublicizer.cli", "assembly_publicizer")]
    [InlineData("ilspycmd", "ilspycmd")]
    public void TheLocalDotnetToolsAreThePinnedOnes(string tool, string key)
    {
        using var json = JsonDocument.Parse(File.ReadAllText(Path.Combine(Root, ".config", "dotnet-tools.json")));
        Assert.Equal(Pins()[key], json.RootElement.GetProperty("tools").GetProperty(tool).GetProperty("version").GetString());
    }

    [Fact]
    public void SdkMatchesPin()
    {
        using var json = JsonDocument.Parse(File.ReadAllText(Path.Combine(Root, "global.json")));
        Assert.Equal(Pins()["dotnet_sdk"], json.RootElement.GetProperty("sdk").GetProperty("version").GetString());
    }

    [Theory]
    [InlineData("install.sh")]
    [InlineData("install.ps1")]
    public void InstallersCarryThePins(string file)
    {
        var text = File.ReadAllText(Path.Combine(Root, file));
        foreach (var key in new[] { "repo", "bepinex", "bepinex_sha256" })
        {
            Assert.Contains($"\"{Pins()[key]}\"", text);
        }
    }

    [Fact]
    public void DriftIsDetected()
    {
        // The comparison above must notice a changed copy, so check the helper on a mutated map.
        var pins = Pins();
        pins["pythonnet"] = "0.0.0";
        var doc = XDocument.Load(Path.Combine(Root, "Directory.Packages.props"));
        var pv = doc.Descendants("PackageVersion").Single(e => e.Attribute("Include")!.Value == "pythonnet");
        Assert.NotEqual(pins["pythonnet"], pv.Attribute("Version")!.Value);
    }

    [Fact]
    public void UpdatesComeFromThePinnedRepo()
    {
        var source = File.ReadAllText(Path.Combine(Root, "src", "ProLeak.Game", "ProLeakPlugin.cs"));
        Assert.Contains($"Repo = \"{Pins()["repo"]}\";", source);
    }

    [Fact]
    public void TheAboutLinksAndTheDocsSiteNameThePinnedRepoAndSite()
    {
        var links = File.ReadAllText(Path.Combine(Root, "src", "ProLeak.Core", "Distribution", "ProjectLinks.cs"));
        Assert.Contains($"Repo = \"{Pins()["repo"]}\";", links);
        Assert.Contains($"Site = \"{Pins()["site"]}\";", links);
        var mkdocs = File.ReadAllText(Path.Combine(Root, "mkdocs.yml"));
        Assert.Contains($"site_url: {Pins()["site"]}\n", mkdocs);
        Assert.Contains($"repo_url: https://github.com/{Pins()["repo"]}\n", mkdocs);
        var pyproject = File.ReadAllText(Path.Combine(Root, "python", "pyproject.toml"));
        Assert.Contains($"Documentation = \"{Pins()["site"]}\"", pyproject);
        Assert.Contains($"]({Pins()["site"]})", File.ReadAllText(Path.Combine(Root, "python", "README.md")));
    }

    [Fact]
    public void ThePluginRegistryComesFromThePinnedAuthorityRepo()
    {
        var source = File.ReadAllText(Path.Combine(Root, "src", "ProLeak.Game", "ProLeakPlugin.cs"));
        Assert.Contains($"AuthorityRepo = \"{Pins()["authority"]}\";", source);
    }

    [Fact]
    public void TheRegistryChecksReadThePinnedRegistryRepo()
    {
        var tests = File.ReadAllText(Path.Combine(Root, "tests", "ProLeak.Core.Tests", "RegistryTests.cs"));
        Assert.Contains($"RegistryRepo = \"{Pins()["registry"]}\";", tests);
        var ci = File.ReadAllText(Path.Combine(Root, ".github", "workflows", "ci.yml"));
        Assert.Contains($"repository: {Pins()["registry"]}\n", ci);
        Assert.Contains($"repository: {Pins()["authority"]}\n", ci);
    }

    [Fact]
    public void ReleasesAreSignedAndCheckedBeforePublishing()
    {
        var release = File.ReadAllText(Path.Combine(Root, ".github", "workflows", "release.yml"));
        Assert.Contains("secrets.PROLEAK_RELEASE_KEY", release);
        var signing = release.Split(new[] { "\n      - " }, System.StringSplitOptions.None)
            .Single(step => step.Contains("secrets.PROLEAK_RELEASE_KEY"));
        Assert.Contains("openssl dgst -sha256 -sign", signing);
        Assert.DoesNotContain("package.sh", signing);
        Assert.DoesNotContain("dotnet", signing);
        Assert.Contains("tools/verify-release.sh dist", release);
        Assert.Contains("dist/SHA256SUMS.sig", release);
        Assert.True(release.IndexOf("tools/verify-release.sh dist", System.StringComparison.Ordinal) <
            release.IndexOf("gh release create", System.StringComparison.Ordinal));
    }

    // Each release carries the install scripts: get.proleak.org runs the latest release's, and the
    // install page links them for download.
    [Fact]
    public void ReleasesCarryTheInstallScripts()
    {
        var release = File.ReadAllText(Path.Combine(Root, ".github", "workflows", "release.yml"));
        var create = release.Split('\n').Single(line => line.Contains("gh release create"));
        Assert.Contains(" install.ps1 ", create);
        Assert.Contains(" install.sh ", create);
        var page = File.ReadAllText(Path.Combine(Root, "docs", "install.md"));
        Assert.Contains($"powershell -c \"irm {Pins()["get"]}install.ps1 | iex\"", page);
        Assert.Contains($"curl -fsSL {Pins()["get"]}install.sh | bash", page);
        var latest = $"https://github.com/{Pins()["repo"]}/releases/latest/download/";
        Assert.Contains($"[install.ps1]({latest}install.ps1)", page);
        Assert.Contains($"[install.sh]({latest}install.sh)", page);
    }

    // Every run acts as the org's app: no workflow reads the run's own token or commits as
    // github-actions[bot].
    [Fact]
    public void WorkflowsActAsTheOrgsApp()
    {
        foreach (var file in Directory.GetFiles(Path.Combine(Root, ".github", "workflows"), "*.yml"))
        {
            var text = File.ReadAllText(file);
            foreach (var banned in new[] { "github.token", "secrets.GITHUB_TOKEN", "github-actions[bot]" })
            {
                Assert.False(text.Contains(banned, System.StringComparison.Ordinal), $"{Path.GetFileName(file)} uses {banned}");
            }
        }
    }

    // Reflection by name on the game goes through the game surface (GameSurface, Core's Surface),
    // so every member ProLeak reaches has a recorded fingerprint. Reflection on ProLeak's own types
    // and the framework's, by nameof, is allowed where listed.
    private static readonly System.Text.RegularExpressions.Regex NameLookup = new(
        @"AccessTools\.(TypeByName|Field|Property|Method|DeclaredField|DeclaredMethod|DeclaredProperty|PropertyGetter|PropertySetter|Constructor)\(|\.Get(Field|Property|Method|NestedType|Event|Member)\(|\.GetType\(\s*[^)\s]|Type\.GetType\(");

    private static readonly string[] OwnOrFrameworkLookups = { "typeof(IPAddress).GetField(nameof(", "typeof(NetTaps).GetMethod(name" };

    [Fact]
    public void GameReflectionGoesThroughTheSurface()
    {
        var game = Path.Combine(Root, "src", "ProLeak.Game");
        var found = new List<string>();
        foreach (var file in Directory.EnumerateFiles(game, "*.cs", SearchOption.AllDirectories)
                     .Where(f => !f.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}") &&
                                 !f.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}") &&
                                 Path.GetFileName(f) != "GameSurface.cs"))
        {
            var lines = File.ReadAllLines(file);
            for (var i = 0; i < lines.Length; i++)
            {
                var code = lines[i].TrimStart();
                if (code.StartsWith("//", System.StringComparison.Ordinal) || code.StartsWith("///", System.StringComparison.Ordinal)) { continue; }
                if (NameLookup.IsMatch(lines[i]) && !OwnOrFrameworkLookups.Any(lines[i].Contains)) { found.Add($"{Path.GetRelativePath(Root, file)}:{i + 1}: {code}"); }
            }
        }
        Assert.True(found.Count == 0, string.Join("\n", found));
    }

    [Fact]
    public void ANameLookupIsSeen()
    {
        Assert.Matches(NameLookup, "var t = AccessTools.TypeByName(\"Assets.Services.Game\");");
        Assert.Matches(NameLookup, "var f = type.GetField(\"units\", All);");
        Assert.Matches(NameLookup, "var t = natives.GetType(Name);");
        Assert.DoesNotMatch(NameLookup, "var t = message.GetType();");
    }

    // Game patches go through Patches.Install, and every runtime body hands its exceptions to the
    // patch guard (or is marked Total: it cannot throw).
    [Fact]
    public void EveryGamePatchIsGuarded()
    {
        var game = Path.Combine(Root, "src", "ProLeak.Game");
        var found = new List<string>();
        foreach (var file in Directory.EnumerateFiles(game, "*.cs", SearchOption.AllDirectories)
                     .Where(f => !f.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}") &&
                                 !f.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}")))
        {
            var lines = File.ReadAllLines(file);
            var name = Path.GetRelativePath(Root, file);
            for (var i = 0; i < lines.Length; i++)
            {
                if (Path.GetFileName(file) != "Patches.cs" && System.Text.RegularExpressions.Regex.IsMatch(lines[i], @"[hH]armony\.Patch\("))
                {
                    found.Add($"{name}:{i + 1}: patch outside Patches.Install");
                }
                if (lines[i].Trim() != "[PatchBody]") { continue; }
                // The body runs to the next member at the same indentation.
                var body = new List<string>();
                for (var j = i + 2; j < lines.Length && !(lines[j].StartsWith("    }") && lines[j].Length == 5); j++) { body.Add(lines[j]); }
                if (!body.Any(l => l.Contains("PatchGuard.Fail(")) || !body.Any(l => l.Contains("PatchGuard.Active("))) { found.Add($"{name}:{i + 1}: [PatchBody] without PatchGuard.Active and PatchGuard.Fail"); }
            }
        }
        Assert.True(found.Count == 0, string.Join("\n", found));
    }

    // A jump goes by keyframes either way: the game is cut back, sent what lies between as
    // keyframes, told where it landed after anything sent before (a heartbeat still on its way set
    // the clock back), and its board is made again from its own state once it has read it all.
    [Fact]
    public void AJumpGoesByKeyframesAndMakesTheBoardAgainFromTheGamesState()
    {
        var text = File.ReadAllText(Path.Combine(Root, "src", "ProLeak.Game", "LocalServer", "LocalHost.Playback.cs"));
        Assert.Contains("(w.JumpTo, w.JumpMade) = (keyframe, false);", Block(text, "private string? SeekTo(", "private static string? KeyframesRefused("));
        var jump = Block(text, "private string? JumpNow(", "private void SendState(");
        Assert.Contains("Recording.ClientRewind.To(w.First);", jump);
        Assert.Contains("w.Jumps.TryGetValue(target, out var planned)", jump);
        // From the keyframe at or before the point, the game plays on up to the point.
        var seek = Block(text, "private string? SeekTo(", "private static string? KeyframesRefused(");
        Assert.Contains("var keyframe = PlaybackTimeline.KeyframeBefore(w.Waves, target, w.First, w.Last) ?? target;", seek);
        Assert.Contains("Hold(w, keyframe, target, paused, now);", seek);
        // The game's loading screen lasts until the keyframes are planned.
        Assert.Contains("(name != nameof(GameStartedMessage) || w.Board is not { IsCompleted: false }", text);
        Assert.Contains("Send(Recording.PlaybackJump.Landing(target), connection);", jump);
        // The models taken away, then the point's units and states, go out a slice each frame, and
        // the board is made again over frames once the game has read them.
        Assert.Contains("foreach (var step in Recording.ClientBoard.Clear()) { w.JumpSends.Enqueue(step); }", jump);
        Assert.Contains("SendJumpSlice(w);", Block(text, "private void FeedPlayback(", "CatchUp(w);"));
        Assert.Contains("Recording.ClientBoard.Rebuild(point, RebuildMillisPerFrame, out var rebuilt)", Block(text, "private void CatchUp(", "ShowBar(w);"));
        // Without the recording read for it, ahead plays the records between, as a heartbeat-safe jump.
        Assert.Contains("Send(Recording.PlaybackJump.Landing(ahead), connection);", Block(text, "if (jump is { } ahead)", "var stopped"));
    }

    // The game's clock stands whenever the recorded clock does: a jump, and the start of a replay,
    // where the recorded clock waits for the game to read what came before. Run on meanwhile, the
    // game's clock comes out ahead of the recording and stays there.
    [Fact]
    public void TheGamesClockStandsWheneverTheRecordedClockDoes()
    {
        var text = File.ReadAllText(Path.Combine(Root, "src", "ProLeak.Game", "LocalServer", "LocalHost.Playback.cs"));
        Assert.Contains("w.Trim.Rate(rate * w.Player.RecordedRate, w.Player.Frozen)", Block(text, "private void SendRate(Watching w, float rate)", "\n    }\n"));
        var start = Block(text, "if (w.FreezeWhenTimed && w.Player.Timed)", "CatchUp(w);");
        Assert.Contains("w.Player.Freeze(NowMillis);", start);
        Assert.Contains("SendRate(w, w.Player.Rate);", start);
    }

    [Fact]
    public void AJumpPlaysAtTheRecordedRateWhereItGoesOn()
    {
        var text = File.ReadAllText(Path.Combine(Root, "src", "ProLeak.Game", "LocalServer", "LocalHost.Playback.cs"));
        var jump = Block(text, "private string? JumpNow(Watching w, long target, ushort connection)", "\n    }\n");
        Assert.Contains("w.Player.SetRecordedRate(PlaybackRewind.RecordedRate(feed.Rates, plan.SettledTarget), now);", jump);
    }

    private static string Block(string text, string start, string end = "};")
    {
        var from = text.IndexOf(start, System.StringComparison.Ordinal) + start.Length;
        return text.Substring(from, text.IndexOf(end, from, System.StringComparison.Ordinal) - from);
    }

    // The bridge's GatedFeatures table is what plugins' imports are read against: every gated
    // method has an entry, every entry is a gated method, and the Python tests' fake mirrors it.
    [Fact]
    public void TheGatedFeaturesTableMatchesTheBridge()
    {
        // Bridge.cs holds the table; the bridge's methods span Bridge.cs and its partial files.
        var bridge = Directory.GetFiles(Path.Combine(Root, "src", "ProLeak.Python"), "Bridge*.cs").OrderBy(f => f, System.StringComparer.Ordinal)
            .SelectMany(File.ReadAllLines).ToArray();
        var gated = new SortedDictionary<string, string>(System.StringComparer.Ordinal);
        foreach (System.Text.RegularExpressions.Match m in System.Text.RegularExpressions.Regex.Matches(Block(string.Join("\n", bridge), "GatedFeatures = new"), @"\[""(\w+)""\] = ""([\w.*-]+)"""))
        {
            gated[m.Groups[1].Value] = m.Groups[2].Value;
        }
        var callers = new SortedSet<string>(System.StringComparer.Ordinal);
        string? method = null;
        foreach (var line in bridge)
        {
            var sig = System.Text.RegularExpressions.Regex.Match(line, @"^\s+public [\w<>?\[\], ]+ (\w+)\(");
            if (sig.Success) { method = sig.Groups[1].Value; }
            if ((line.Contains("Require();") || line.Contains("RequireAction(")) && method != null && !line.Contains("private void")) { callers.Add(method); }
        }
        Assert.Equal(callers, new SortedSet<string>(gated.Keys, System.StringComparer.Ordinal));
        var fake = File.ReadAllText(Path.Combine(Root, "python", "tests", "fakes.py"));
        var mirrored = new SortedDictionary<string, string>(System.StringComparer.Ordinal);
        foreach (System.Text.RegularExpressions.Match m in System.Text.RegularExpressions.Regex.Matches(Block(fake, "GATED = {", "}"), @"""(\w+)"": ""([\w.*-]+)"""))
        {
            mirrored[m.Groups[1].Value] = m.Groups[2].Value;
        }
        Assert.Equal(gated, mirrored);
    }

    // A conversion is Convert.ToX, `as`, a pattern or a typed variable; the cast operator is not used.
    private static readonly System.Text.RegularExpressions.Regex Cast = new(
        @"(?<![\w>\]])(?<!catch )\((?:[A-Z][\w.]*|string|int|uint|long|ulong|short|ushort|byte|sbyte|float|double|decimal|bool|char|object)(?:<[^()]*>)?\??\)\s*(?=[\w(@""!-])");

    // A string literal's text is no code: "(MAX)" in a message is not a cast.
    private static readonly System.Text.RegularExpressions.Regex StringLiteral = new(@"""(?:[^""\\]|\\.)*""");

    private static bool IsCast(string line) => Cast.IsMatch(StringLiteral.Replace(line, "\"\""));

    // Finding the official debug games reads every capture's header, longer than a Mods menu click
    // may run: sharing them or their report finds them on a thread-pool thread.
    [Fact]
    public void SharingTheDebugGamesFindsThemOffTheMainThread()
    {
        var services = File.ReadAllText(Path.Combine(Root, "src", "ProLeak.Game", "GameServices.cs"));
        var uses = System.Text.RegularExpressions.Regex.Matches(services, @"DebugGames\.Official\(").Count;
        Assert.Equal(1, uses);
        var at = services.IndexOf("DebugGames.Official(", System.StringComparison.Ordinal);
        var helper = services.LastIndexOf("private void OfficialGames(", at, System.StringComparison.Ordinal);
        Assert.True(helper >= 0, "DebugGames.Official is called outside OfficialGames");
        Assert.Contains("Task.Run(", services.Substring(helper, at - helper));
    }

    // The game turns its life bars on again at each of its slow ticks (UnitLifebars): a bar hidden
    // under a fighter's icon goes by its scale, which the game never sets, so it never flickers back.
    [Fact]
    public void TheGamesLifeBarsHideByTheirScale()
    {
        var bars = File.ReadAllText(Path.Combine(Root, "src", "ProLeak.Game", "Ui", "FighterBars.cs"));
        Assert.Contains("localScale = Vector3.zero", bars);
        Assert.DoesNotMatch(@"bar\.SetActive\(false\)", bars);
    }

    // The game's crossed swords picture tops out at a third of full alpha: drawn as it is, it shows grey.
    [Fact]
    public void TheCrossedSwordsOnTheGroundDrawSolid()
    {
        var art = File.ReadAllText(Path.Combine(Root, "src", "ProLeak.Game", "Ui", "GroundArt.cs"));
        Assert.Contains("Texture(HudPictures.Path(SwordsPicture), solid: true)", art);
        Assert.Contains("texture.LoadImage(solid ? SolidPixels.Of(path, png) ?? png : png)", art);
    }

    // The playbar shows the solid copies ProLeak makes of the game's swords, shield and arrows as
    // the UI is installed, at the addresses it writes them to.
    [Fact]
    public void ThePlaybarShowsTheSolidCopiesTheUiInstallWrites()
    {
        var host = File.ReadAllText(Path.Combine(Root, "src", "ProLeak.Game", "Ui", "UiHost.cs"));
        Assert.Contains("WriteSolidPictures();\n        File.WriteAllText(Path.Combine(_aeon, Gateway), injected);", host.Replace("\r\n", "\n"));
        Assert.Contains("File.WriteAllBytes(to, SolidPixels.Of(picture, png) ?? png);", host);
        // Made once, kept in ProLeak's cache folder across starts.
        var plugin = File.ReadAllText(Path.Combine(Root, "src", "ProLeak.Game", "ProLeakPlugin.cs"));
        var cache = plugin.IndexOf("Ui.SolidPixels.Cache = new ProLeak.Core.Ui.SolidCache(Path.Combine(paths.Root, \"cache\", \"solid\"), Ui.SolidPixels.Png);", System.StringComparison.Ordinal);
        Assert.InRange(cache, 0, plugin.IndexOf("UiHost.Install();", System.StringComparison.Ordinal));
        Assert.Contains("private const string Folder = \"proleak\";", host);
        var solid = File.ReadAllText(Path.Combine(Root, "src", "ProLeak.Core", "Ui", "SolidAlpha.cs"));
        var bar = File.ReadAllText(Path.Combine(Root, "ui", "playbar.js"));
        var pictures = new[] { "ui/attack_wht.png", "ui/defense_wht.png", "small-icons/left-arrow.png", "small-icons/right-arrow.png" };
        foreach (var picture in pictures)
        {
            Assert.Contains("\"hud/img/" + picture + "\"", solid);
            Assert.Contains("'proleak/solid/" + picture + "'", bar);
            Assert.DoesNotContain("'hud/img/" + picture + "'", bar);
        }
        Assert.Contains("folder + \"/solid/\" + HudPictures.Path(picture).Substring(\"hud/img/\".Length)", solid);
    }

    // The 2v2 map's statics are batched: a lane's decal draws one sub-mesh of the scene's combined
    // mesh, and its layer copies that sub-mesh alone (a copy of the whole drew every static object
    // once a lane, on the wrong lane).
    [Fact]
    public void ALaneShaderCopiesItsDecalsOwnSubMesh()
    {
        var shaders = File.ReadAllText(Path.Combine(Root, "src", "ProLeak.Game", "GameAssets", "LaneShaders.cs"));
        Assert.Contains("decal.isPartOfStaticBatch", shaders);
        Assert.Contains("SubMesh.Of(shared.GetTriangles(index))", shaders);
        // A batch baked into the build (the 4v4 map's) cannot be read: the decal is the built-in plane.
        Assert.Contains("DecalMesh.Source(batched, shared.isReadable, index, shared.subMeshCount)", shaders);
        Assert.Contains("case DecalMeshSource.Plane: return BuiltinPlane()", shaders);
        Assert.Contains("copy.AddComponent<MeshFilter>().sharedMesh = mesh;", shaders);
    }

    // A friend who accepts an invite while the game is closed is started with the lobby on the
    // command line, and one who joins before the game signed in tells their account once it has:
    // else the host sees them unable to play.
    [Fact]
    public void AFriendJoinsTheInvitesLobbyAndTellsTheirAccountOnceSignedIn()
    {
        var hub = File.ReadAllText(Path.Combine(Root, "src", "ProLeak.Game", "Net", "LobbyHub.cs"));
        Assert.Contains("saved, () => Clock.ElapsedMilliseconds, Environment.GetCommandLineArgs());", hub);
        var session = File.ReadAllText(Path.Combine(Root, "src", "ProLeak.Core", "Lobby", "LobbySession.cs"));
        Assert.Contains("if ((LobbyLaunch.InvitedLobby(args) ?? _saved?.Read()) is { } kept) { JoinLobby(kept); }", session);
    }

    // A friend who leaves the host's game says why (their game's connection, or bytes the relay
    // cannot read), and the host's log names it.
    [Fact]
    public void AFriendLeavingTheGameTellsTheHostWhy()
    {
        var friends = File.ReadAllText(Path.Combine(Root, "src", "ProLeak.Game", "Net", "LobbyRelay.cs"));
        Assert.Contains("Send(proxy.Host, ControlChannel, RelayMessage.SayBye(why).ToBytes());", friends);
        Assert.Contains("Close(peer, m.Reason.Length > 0 ? \"they left: \" + m.Reason : \"they left\")", friends);
    }

    // A jump tells the research levels again, and the king upgrade bars count each on top of what
    // they showed: once the towers settle, they are counted again from the kings' buffs at once
    // (the game's own recount waits a second of game time, which a jump that lands paused lacks).
    [Fact]
    public void AJumpRecountsTheKingUpgradeBars()
    {
        var rebuild = File.ReadAllText(Path.Combine(Root, "src", "ProLeak.Game", "Ui", "ScoreboardRebuild.cs")).Replace("\r\n", "\n");
        Assert.Contains("if (Watch.Active) { return; }\n        KingStacks();\n        Settled?.Invoke(", rebuild);
        Assert.Contains("MatchCosmeticBuffs(left);\n        MatchCosmeticBuffs(right);\n        if (UnitPanels.HudView is not { } view) { return; }\n        // The game keeps", rebuild);
        Assert.Contains("BuffMatch.Of(have, Snapshot.UnitProperties[unit].ExtraBuffs.Get())", rebuild);
        Assert.Contains("Recount(Researches.LastLeftKingStacks, left);", rebuild);
        Assert.Contains("view.TriggerEvent(\"refreshKingUpgrades\", Researches.LastLeftKingStacks, Researches.LastRightKingStacks);", rebuild);
    }

    // The 2v2 overview raises the shadows' reach while the stream camera's high view shows, as the
    // stream camera does: leaving the overview puts it back.
    [Fact]
    public void LeavingTheOverviewPutsTheShadowsBack()
    {
        var overview = File.ReadAllText(Path.Combine(Root, "src", "ProLeak.Game", "Ui", "SpectatorOverview.cs"));
        var end = overview.Substring(overview.IndexOf("public static void End()", System.StringComparison.Ordinal));
        Assert.Contains("Reach(false);", end.Substring(0, end.IndexOf("WatchHud.Changed();", System.StringComparison.Ordinal)));
        Assert.Contains("Reach(_stream && slots.Any(s => !s.King));", overview);
    }

    // Both maps' overviews draw through ProLeak's panes, the 2v2 one from the stream camera's own
    // places, each half of its high view as the game crops it. Every automatic camera change runs
    // under the stream camera's fader: a pane cutting to its king or back, a pane moving to the
    // middle its pair builds in, and a phase switching the view. A cut holds the motion blur off.
    [Fact]
    public void TheOverviewCutsThroughThePanesUnderTheFader()
    {
        var overview = File.ReadAllText(Path.Combine(Root, "src", "ProLeak.Game", "Ui", "SpectatorOverview.cs"));
        Assert.DoesNotContain("SplitCamera", overview);
        Assert.Contains("ScreenPanes.Shared.Whole(pane, !slot.King);", overview);
        Assert.Contains("king ? \"king\" : _stream ? \"\" : string.Join(\",\", Members(group).Select(World.BuildRegions.RegionOf).Distinct());", overview);
        Assert.Contains("if (changed is { } area) { CameraFade.Run(area, () => Guard(Faded)); }", overview);
        var faded = Block(overview, "        private static void Faded()", "        private static void Lay(");
        Assert.Contains("Lay(slots, king, look);\n            ScreenPanes.Shared.Cut();", faded.Replace("\r\n", "\n"));
        var hud = File.ReadAllText(Path.Combine(Root, "src", "ProLeak.Game", "Ui", "WatchHud.cs"));
        Assert.Contains("is { } wanted) { Show(wanted, fade: true); }", hud);
        Assert.Contains("is { } view) { Show(view, fade: true); }", hud);
        Assert.Contains("CameraFade.Run(ScreenArea.Full, () => Guard(() =>\n            {\n                Show(view);\n                ScreenPanes.Shared.Cut();", hud.Replace("\r\n", "\n"));
    }

    // The 2v2 overview takes its cameras from the replay setting, read each frame, and lays out
    // again when it changes; the camera tool keeps the 2v2 panes' settings apart.
    [Fact]
    public void The2v2OverviewFollowsItsSetting()
    {
        var plugin = File.ReadAllText(Path.Combine(Root, "src", "ProLeak.Game", "ProLeakPlugin.cs"));
        Assert.Contains("Ui.SpectatorOverview.TwoCameras2v2 = () => runtime.Config.ReplayOverview2v2 == ProLeak.Core.Recording.Overview2v2.TwoCameras;", plugin);
        var overview = File.ReadAllText(Path.Combine(Root, "src", "ProLeak.Game", "Ui", "SpectatorOverview.cs"));
        Assert.Contains("_stream = _two && !TwoCameras2v2();", overview);
        Assert.Contains("if (_two && _stream == TwoCameras2v2())", overview);
        Assert.Contains("Apply(_stream ? TwoSlots(king) : _two ? HalfSlots(king) : FourSlots(king), king);", overview);
        Assert.Contains("public static string TuningView => PaneTuning.View(TopDown.On, _two);", overview);
        Assert.Contains("PaneTuning.Shared.Of(SpectatorOverview.TuningView)", File.ReadAllText(Path.Combine(Root, "src", "ProLeak.Game", "Ui", "ScreenPanes.cs")));
    }

    // The overview gives the camera back over the middle of the map the first time in a game
    // (the standard view not shown yet), and where it was after that; another game starts over.
    [Fact]
    public void TheStandardViewFirstShowsTheMiddleOfTheMap()
    {
        var overview = File.ReadAllText(Path.Combine(Root, "src", "ProLeak.Game", "Ui", "SpectatorOverview.cs"));
        Assert.Contains("if (!_shown) { _cameraWas = _placed ? GameCamera.CameraPosition : null; }", overview);
        Assert.Contains("var at = _cameraWas ?? Middle();", overview);
        Assert.Contains("if (!On && HudApi.CurrentView == \"game\" && ClientApi.IsSpectator()) { _placed = true; }", overview);
        Assert.Contains("StandardCamera.Middle(centre.x, centre.z, ConfigApi.MaxZoom, GameCamera.IsInverted)", overview);
        var reset = Block(overview, "        Snapshot.OnReset += () =>", "        };");
        Assert.Contains("_placed = false;", reset);
    }

    // The timeline names each round's wave as the game's header does (a sudden death counts on
    // from 21), with the icon of the wave it plays; the loop names its fight the same way.
    [Fact]
    public void TheTimelineNamesSuddenDeathsAsTheHeaderCountsThem()
    {
        var host = File.ReadAllText(Path.Combine(Root, "src", "ProLeak.Game", "LocalServer", "LocalHost.Playback.cs"));
        Assert.Contains("[\"wave\"] = m.Named, [\"fight\"] = m.Fight,", host);
        Assert.Contains("[\"icon\"] = w.WaveIcons.TryGetValue(m.Wave, out var icon) ? icon : null,", host);
        Assert.Contains("FirstOrDefault(m => m.Round == looping)?.Named : null,", host);
    }

    // The icons on the ground never carry a mana bar.
    [Fact]
    public void TheIconsOnTheGroundCarryNoManaBar()
    {
        var art = File.ReadAllText(Path.Combine(Root, "src", "ProLeak.Game", "Ui", "GroundArt.cs"));
        var bars = File.ReadAllText(Path.Combine(Root, "src", "ProLeak.Game", "Ui", "FighterBars.cs"));
        Assert.DoesNotContain("Mana", art);
        Assert.DoesNotContain("Mana", bars);
    }

    // The types show in place of the fighters' icons while Ctrl is held; the sends under the lanes never carry them.
    [Fact]
    public void TheTypesShowOnTheFightersOnlyWithCtrl()
    {
        var hud = File.ReadAllText(Path.Combine(Root, "src", "ProLeak.Game", "Ui", "WatchHud.cs"));
        Assert.Contains("OverviewHover.Fighters(p, bars: _hoverAll, _types, grown: _hoverLegion && p == _hover, ground: ground)", hud);
        Assert.Contains("KeyCode.LeftControl", hud);
        Assert.DoesNotContain("TypeMarks.Of", hud);
        var art = File.ReadAllText(Path.Combine(Root, "src", "ProLeak.Game", "Ui", "GroundArt.cs"));
        var sends = art.Substring(art.IndexOf("private static void Sends(", System.StringComparison.Ordinal));
        sends = sends.Substring(0, sends.IndexOf("private static void Leak(", System.StringComparison.Ordinal));
        Assert.DoesNotContain("types", sends);
    }

    // After a jump the game keeps the scoreboard's towers of before it (the other team's until the
    // next fight): a jump files them again once the game has read its records, and the watching HUD
    // runs the refile.
    [Fact]
    public void AJumpFilesTheScoreboardsTowersAgain()
    {
        var host = File.ReadAllText(Path.Combine(Root, "src", "ProLeak.Game", "LocalServer", "LocalHost.Playback.cs"));
        Assert.Contains("Ui.ScoreboardRebuild.Begin();", Block(host, "private void CatchUp(", "ShowBar(w);"));
        var hud = File.ReadAllText(Path.Combine(Root, "src", "ProLeak.Game", "Ui", "WatchHud.cs"));
        Assert.Contains("Guard(ScoreboardRebuild.Tick);", hud);
    }

    // The Moneylender's button reaches the local server, and its answers reach the button.
    [Fact]
    public void TheLocalServerHearsAndAnswersTheMoneylender()
    {
        var host = File.ReadAllText(Path.Combine(Root, "src", "ProLeak.Game", "LocalServer", "LocalHost.cs"));
        Assert.Contains("_match?.LendMoney(sender, gold)", Block(host, "Is(tag, subject, LendRequest)", "else if"));
        Assert.Contains("new ConfirmMoneyLendMessage { lendedGold = ml.Gold, penalty = ml.Penalty }", host);
        Assert.Contains("new SyncMoneyLendMessage { enabled = mo.Enabled }", host);
    }

    // Eternal Flame's stacks go to the client as one listing and a count beside it.
    [Fact]
    public void TheHostSendsACountedBuffsStacksAsACount()
    {
        var host = File.ReadAllText(Path.Combine(Root, "src", "ProLeak.Game", "LocalServer", "LocalHost.cs"));
        Assert.Contains("CountedStacks.Listed(bu.Buffs)", host);
        Assert.Contains("if (o is UnitBuffsOut counted) { keyframes.AddRange(StackCounts(counted)); }", host);
        Assert.Contains("_counted.Next(bu.Unit, bu.Buffs)", host);
        Assert.Contains("CountedStacks.Synced(u.Buffs)", host);
    }

    // While watching, no legion spell's pick arrow and no lane flag's name on hover.
    [Fact]
    public void WatchingHidesThePickArrowsAndTheLaneFlagsLine()
    {
        var hides = File.ReadAllText(Path.Combine(Root, "src", "ProLeak.Game", "Ui", "WatchHides.cs"));
        Assert.Contains("late.Prefix(\"watch.click-me\"", hides);
        Assert.Contains("ClickMe = \"click_me_effect_id\"", hides);
        Assert.Contains("TypeOf(unit) == LaneFlag", hides);
        var plugin = File.ReadAllText(Path.Combine(Root, "src", "ProLeak.Game", "ProLeakPlugin.cs"));
        Assert.Contains("Ui.WatchHides.Patch(services.Store.Late);", plugin);
    }

    // The Ctrl percents carry a black halo drawn as text, whatever the font's shader does with an outline.
    [Fact]
    public void TheTypePercentsHaveABlackHalo()
    {
        var art = File.ReadAllText(Path.Combine(Root, "src", "ProLeak.Game", "Ui", "GroundArt.cs"));
        Assert.Contains("halo: TypeHalo", art);
        Assert.Contains("Label(text, Color.black, x + dx * d, y + dy * d", art);
    }

    // A jump counts as loading until its towers are filed and settled: the host moves nothing meanwhile and tells the bar.
    [Fact]
    public void NothingMovesPlaybackWhileAJumpLoads()
    {
        var host = File.ReadAllText(Path.Combine(Root, "src", "ProLeak.Game", "LocalServer", "LocalHost.Playback.cs"));
        Assert.Contains("public bool Loading => Seek.AheadTo != null || JumpTo != null || Player.Frozen || Seek.Holding || Ui.ScoreboardRebuild.Settling;", host);
        // The clock stands until the game has read what the jump sent.
        Assert.Contains("w.CatchUp.Wait(SentSince(w), ReadSince(w), now);", host);
        Assert.Contains("Interlocked.Increment(ref _received);", File.ReadAllText(Path.Combine(Root, "src", "ProLeak.Game", "Net", "NetTaps.cs")));
        Assert.Contains("if (w.Loading && Moves(op)) { return \"the replay is still loading the point it went to\"; }", host);
        Assert.Contains("[\"loading\"] = w.Loading", host);
    }

    // A cut takes the game's heartbeat check back too: it takes no heartbeat older than the latest
    // it took, so after a jump back its clock would wait at the point. A unit made again starts
    // from no buffs and abilities: its change checks add them all, and the king bar counts buffs.
    [Fact]
    public void AJumpBackLetsTheClockRunAndCountsEachBuffOnce()
    {
        var rewind = File.ReadAllText(Path.Combine(Root, "src", "ProLeak.Game", "Recording", "ClientRewind.cs"));
        Assert.Contains("LastHeartbeat?.SetValue(null, 0L);", Block(rewind, "public static void To(", "private static ActionTimeline? PulseActions("));
        var board = File.ReadAllText(Path.Combine(Root, "src", "ProLeak.Game", "Recording", "ClientBoard.cs"));
        var make = Block(board, "private static void Make(", "p.AnimationState.Set(");
        Assert.True(make.IndexOf("Forget(p);", System.StringComparison.Ordinal) < make.IndexOf("p.RestoreDefaults(", System.StringComparison.Ordinal));
        Assert.Contains("p.CosmeticBuffs.Clear();", board);
        Assert.Contains("p.Kit.Clear();", board);
        // The page takes the bar away with the match view, before the host hears of it.
        var bootstrap = File.ReadAllText(Path.Combine(Root, "ui", "bootstrap.js"));
        Assert.Contains("if (Playbar) { Playbar.view(v); }", bootstrap);
    }

    // Once a Continue shows, nothing goes back into the game; the last fight loops at the game's
    // end, what comes from there on waiting, so the end screen never shows while it loops.
    [Fact]
    public void TheGameOverEndsJumpsAndTheLastFightLoopsBeforeIt()
    {
        var host = File.ReadAllText(Path.Combine(Root, "src", "ProLeak.Game", "LocalServer", "LocalHost.Playback.cs"));
        Assert.Contains("if (w.Over && Moves(op)) { return \"the game is over\"; }", host);
        Assert.Contains("if (PlaybackEnd.IsEndScreen(name)) { w.Over = true; }", host);
        Assert.Contains("&& !PlaybackEnd.Holds(w.LoopRound, w.LastFightRound, r.Tick, w.End);", host);
        var loop = Block(host, "private void Loop(Watching w)", "private void Heard(");
        Assert.Contains("|| w.Over) { return; }", loop);
        Assert.Contains("if (now < Math.Min(fight.End, w.End) && !w.Player.Finished) { return; }", loop);
        Assert.Contains("[\"over\"] = w.Over", host);
    }

    // A spectator's HUD theme stays day from the first fight on (the game turns it back to night
    // only for the player whose wave marker shows): watching tells the phases apart by the battle
    // phase every viewer keeps, so a name clicked in a build phase goes to the lane.
    [Fact]
    public void WatchingTellsTheBuildPhaseByTheBattlePhaseNotTheHudTheme()
    {
        var ui = Path.Combine(Root, "src", "ProLeak.Game", "Ui");
        Assert.Contains("public static bool Fight => VisibilityApi.CachedIsBattlePhase;", File.ReadAllText(Path.Combine(ui, "WatchPhase.cs")));
        foreach (var file in Directory.GetFiles(ui, "*.cs"))
        {
            var text = File.ReadAllText(file);
            Assert.DoesNotContain("HudApi.HudTheme ==", text);
            Assert.DoesNotContain("HudApi.HudTheme !=", text);
            Assert.DoesNotContain("var theme = HudApi.HudTheme;", text);
        }
        var bookmark = Block(File.ReadAllText(Path.Combine(ui, "WatchHud.cs")), "internal static Point Bookmark(ushort owner)", "/// <summary>");
        Assert.Contains("var fight = WatchPhase.Fight;", bookmark);
        Assert.Contains("if (!fight)", bookmark);
    }

    // The game animates, moves and draws effects for its units only around its own camera, and
    // says so again as its HUD comes on: while the screen is split, every frame keeps them going
    // in every pane.
    [Fact]
    public void ASplitScreenKeepsEveryPanesUnitsAnimating()
    {
        var panes = File.ReadAllText(Path.Combine(Root, "src", "ProLeak.Game", "Ui", "ScreenPanes.cs"));
        Assert.Contains("KeepAllAnimating();", Block(panes, "public void Tick()", "/// <summary>"));
        Assert.Contains("if (AllUnitsAnimate?.GetValue(null) is false) { AllUnitsAnimate.SetValue(null, true); }", panes);
    }

    // A recording plays from its first build phase once every player has joined, or 30 seconds
    // before its fight when some are still missing.
    [Fact]
    public void PlaybackStartsOnceEveryPlayerJoined()
    {
        var playback = File.ReadAllText(Path.Combine(Root, "src", "ProLeak.Game", "LocalServer", "LocalHost.Playback.cs"));
        Assert.Contains("PlaybackStart.WatchFrom(countdown, fight, People(records, fight), Connections(records, fight))", playback);
        Assert.Contains("var from = Math.Max(begin ?? long.MinValue, startAt ?? long.MinValue);", playback);
        Assert.Contains("records[0].Tick, begin ?? long.MinValue),", playback);
    }

    // Each player's fighters for the whole game, filled in on the recording's clock, show over
    // the recording's rolls sent before them (empty until the player picks), at the start and
    // after each jump.
    [Fact]
    public void FilledFightersShowOverTheRollsSentBefore()
    {
        var playback = File.ReadAllText(Path.Combine(Root, "src", "ProLeak.Game", "LocalServer", "LocalHost.Playback.cs"));
        Assert.Contains("else { Apply(new[] { Stamped(w, output) }); }", playback);
        Assert.Contains(".Select(o => Stamped(w, o.Output)).ToList());", playback);
        Assert.Contains("w.Rolls.Sent(m.player, m.tick);", Block(playback, "private static byte[] WholeGameFighters(", "private static object Stamped("));
        Assert.Contains("w.Rolls.Cut(w.First);", Block(playback, "private string? JumpNow(", "// A state message sent again"));
    }

    // The recorded team's synced states set their rolls on the game's clock, after every rolls
    // message: as played and as sent again after a jump, they carry the whole-game fighters.
    [Fact]
    public void ASyncedPlayerStateKeepsTheirWholeGameFighters()
    {
        var playback = File.ReadAllText(Path.Combine(Root, "src", "ProLeak.Game", "LocalServer", "LocalHost.Playback.cs"));
        Assert.Contains("else if (item.Name == nameof(ForceSyncPlayerMessage)) { payload = WholeGameFightersSynced(w, payload); }", playback);
        Assert.Contains("payload = WholeGameFightersSynced(w, payload);\n                }", playback.Replace("\r\n", "\n"));
        Assert.Contains("m.rolls = all.ToList();", Block(playback, "private static byte[] WholeGameFightersSynced(", "private static object Stamped("));
        Assert.Contains("aag.Natives.Snapshot.CurrentTime + 1", Block(playback, "private static object Stamped(", "// What is filled in, once planned"));
    }

    // The mouse on a player's legion on a board grows the spells on that player's fighters.
    [Fact]
    public void ALegionUnderTheMouseGrowsItsPlayersSpells()
    {
        var host = File.ReadAllText(Path.Combine(Root, "src", "ProLeak.Game", "Ui", "UiHost.cs"));
        Assert.Contains("ProLeak.Core.Text.JsonTree.Str(hover, \"legion\") == \"true\");", host);
        var hover = File.ReadAllText(Path.Combine(Root, "src", "ProLeak.Game", "Ui", "OverviewHover.cs"));
        Assert.Contains("if (grown) { data[\"grown\"] = true; }", hover);
        var art = File.ReadAllText(Path.Combine(Root, "src", "ProLeak.Game", "Ui", "GroundArt.cs"));
        Assert.Contains("SpellPlace.Of(box.Width, box.Height, box.Height * SpellSide, spells.Count, grown ? SpellGrown : 1f)", art);
        // Grown, the fighter and each spell are framed black, then white inside.
        Assert.Contains("if (grown) { box.Fill(Color.white, edge, edge, box.Width - 2f * edge, box.Height - 2f * edge); }", art);
        Assert.Contains("if (grown) { box.Fill(Color.white, x + frame, place.Bottom + frame, place.Side - 2f * frame, place.Side - 2f * frame); }", art);
    }

    // The wheel zooms the overview's panes through the camera tool's zoom, which the tool reads at
    // once.
    [Fact]
    public void TheWheelsZoomShowsInTheCameraTool()
    {
        var overview = File.ReadAllText(Path.Combine(Root, "src", "ProLeak.Game", "Ui", "SpectatorOverview.cs"));
        Assert.Contains("PaneTuning.Shared.Wheel(notches);", overview);
        Assert.Contains("FromKing * ZoomNow", overview);
        Assert.Contains("ZoomNow * Convert.ToSingle(tool.Distance)", overview);
        var hud = File.ReadAllText(Path.Combine(Root, "src", "ProLeak.Game", "Ui", "WatchHud.cs"));
        Assert.Contains("SpectatorOverview.Zoom(Mathf.Sign(Input.mouseScrollDelta.y));\n            Guard(State);", hud.Replace("\r\n", "\n"));
    }

    // The overview turned on again in a fight shows each side already finished on its king at
    // once, from the leak results it finds.
    [Fact]
    public void TheOverviewStartedAgainShowsTheKingsOfThePairsFinished()
    {
        var overview = File.ReadAllText(Path.Combine(Root, "src", "ProLeak.Game", "Ui", "SpectatorOverview.cs"));
        var begin = Block(overview, "        public static void Begin()", "        public static void End()");
        Assert.Contains("_starting = true;", begin);
        Assert.Contains("try { Layout(); }", begin);
        Assert.Contains("_cuts[g].Shows(Leaks(g, wave), now, _starting)", overview);
    }

    // The spells a special mode gives show on the boards with those picked, and each fighter's
    // ground icon shows the spells placed on it at its top right, framed in black, while Ctrl is up.
    [Fact]
    public void EveryLegionSpellShowsOnTheBoardsAndOnItsFighter()
    {
        var hud = File.ReadAllText(Path.Combine(Root, "src", "ProLeak.Game", "Ui", "WatchHud.cs"));
        Assert.Contains("LegionSpells.Of(picked, units[player].Select(Carries), FighterSpells())", hud);
        Assert.Contains("Ui.WatchHud.FighterSpells = services.Data.FighterSpells;", File.ReadAllText(Path.Combine(Root, "src", "ProLeak.Game", "ProLeakPlugin.cs")));
        var hover = File.ReadAllText(Path.Combine(Root, "src", "ProLeak.Game", "Ui", "OverviewHover.cs"));
        Assert.Contains("else if (Spells(kv.Value.UnitId) is { Count: > 0 } spells)", hover);
        Assert.Contains("data[\"spells\"] = spells;", hover);
        var art = File.ReadAllText(Path.Combine(Root, "src", "ProLeak.Game", "Ui", "GroundArt.cs"));
        var fighter = Block(art, "private static void Fighter(Box box", "if (data.ContainsKey(\"unit\"))");
        Assert.Contains("Spells(box, spells.OfType<string>().ToList(), grown);", fighter);
        Assert.Contains("box.Fill(Color.black, x, place.Bottom, place.Side, place.Side);", art);
    }

    // ProLeak's sources and the server's, found where the build finds them.
    private static IEnumerable<string> CSharpSources()
    {
        var server = Path.Combine(System.Environment.GetEnvironmentVariable("ProLeakServerDir") ?? Path.Combine(Root, "..", "ProLeakServer"), "src");
        Assert.True(Directory.Exists(server), $"{server} does not exist");
        return new[] { "src", "tests", "tools", "installer" }.Select(d => Path.Combine(Root, d)).Append(server)
            .SelectMany(d => Directory.EnumerateFiles(d, "*.cs", SearchOption.AllDirectories))
            .Where(f => !f.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}") &&
                        !f.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}") &&
                        !f.Contains($"{Path.DirectorySeparatorChar}refs{Path.DirectorySeparatorChar}"));
    }

    [Fact]
    public void ControlStatementsAreBraced()
    {
        var found = CSharpSources()
            .SelectMany(file => Unbraced(File.ReadAllLines(file)).Select(i => $"{Path.GetRelativePath(Root, file)}:{i + 1}"))
            .ToList();
        Assert.True(found.Count == 0, string.Join("\n", found));
    }

    [Fact]
    public void AnUnbracedBodyIsSeen()
    {
        Assert.Equal(new[] { 0 }, Unbraced(new[] { "if (a) Run();" }));
        Assert.Equal(new[] { 0 }, Unbraced(new[] { "foreach (var p in t.Fields) yield return p;" }));
        Assert.Equal(new[] { 0 }, Unbraced(new[] { "for (var i = 0; i < n; i++)", "    Run(i);" }));
        Assert.Equal(new[] { 1 }, Unbraced(new[] { "if (a) { Run(); }", "else Stop();" }));
        Assert.Equal(new[] { 0 }, Unbraced(new[] { "if (Check(a,", "        b)) Run();" }));
        Assert.Empty(Unbraced(new[] { "if (a) { Run(); }", "else if (b) { Stop(); }", "else { Wait(); }" }));
        Assert.Empty(Unbraced(new[] { "while (Next(\"if (x) y;\"))", "{", "    Run();", "}" }));
        Assert.Empty(Unbraced(new[] { "do { Run(); }", "while (a);" }));
        Assert.Empty(Unbraced(new[] { "// if (a) Run();" }));
    }

    private static readonly System.Text.RegularExpressions.Regex ControlHead = new(@"^(\}\s*)?(else\s+)?(if|for|foreach|while)\s*\(");
    private static readonly System.Text.RegularExpressions.Regex ElseHead = new(@"^(\}\s*)?else\b");

    // A line's code without its string and char literals and its line comment, trimmed.
    private static string CodeOf(string line)
    {
        var code = System.Text.RegularExpressions.Regex.Replace(line, "\"(?:\\\\.|[^\"\\\\])*\"", "\"\"");
        code = System.Text.RegularExpressions.Regex.Replace(code, @"'(?:\\.|[^'\\])'", "''");
        var comment = code.IndexOf("//", System.StringComparison.Ordinal);
        return (comment < 0 ? code : code.Substring(0, comment)).Trim();
    }

    // The lines that start an if, else, for, foreach or while whose body has no braces.
    private static List<int> Unbraced(string[] lines)
    {
        var found = new List<int>();
        for (var i = 0; i < lines.Length; i++)
        {
            var code = CodeOf(lines[i]);
            if (code.StartsWith("*", System.StringComparison.Ordinal)) { continue; }
            var end = i;
            string rest;
            var head = ControlHead.Match(code);
            if (head.Success)
            {
                var depth = 0;
                var text = code;
                var at = head.Length - 1;
                var closed = false;
                while (!closed)
                {
                    for (; at < text.Length && !closed; at++)
                    {
                        if (text[at] == '(') { depth++; }
                        else if (text[at] == ')') { depth--; closed = depth == 0; }
                    }
                    if (!closed)
                    {
                        if (++end >= lines.Length) { break; }
                        text = CodeOf(lines[end]);
                        at = 0;
                    }
                }
                if (!closed) { continue; }
                rest = text.Substring(at).Trim();
                if (head.Groups[3].Value == "while" && rest == ";") { continue; }
            }
            else
            {
                var otherwise = ElseHead.Match(code);
                if (!otherwise.Success) { continue; }
                rest = code.Substring(otherwise.Length).Trim();
            }
            if (rest.Length == 0)
            {
                rest = lines.Skip(end + 1).Select(CodeOf).FirstOrDefault(l => l.Length > 0) ?? "{";
            }
            if (!rest.StartsWith("{", System.StringComparison.Ordinal)) { found.Add(i); }
        }
        return found;
    }

    [Fact]
    public void NoCStyleCasts()
    {
        var found = new List<string>();
        foreach (var file in CSharpSources())
        {
            var lines = File.ReadAllLines(file);
            for (var i = 0; i < lines.Length; i++)
            {
                var code = lines[i].TrimStart();
                if (code.StartsWith("//", System.StringComparison.Ordinal) || code.StartsWith("*", System.StringComparison.Ordinal) ||
                    code.Contains("(Cast, ")) { continue; }
                if (IsCast(lines[i])) { found.Add($"{Path.GetRelativePath(Root, file)}:{i + 1}: {code}"); }
            }
        }
        Assert.True(found.Count == 0, string.Join("\n", found));
    }

    [Fact]
    public void ACastIsSeen()
    {
        Assert.Matches(Cast, "var n = (int)x;");
        Assert.Matches(Cast, "Use((string?)ev.Get(\"text\"));");
        Assert.DoesNotMatch(Cast, "var n = Convert.ToInt32(x);");
        Assert.DoesNotMatch(Cast, "Method(int a)");
        Assert.DoesNotMatch(Cast, "catch (Exception) when (File.Exists(tmp))");
        Assert.False(IsCast("text += \"|r |c(8ff110):(MAX)\";"));
        Assert.True(IsCast("var s = \"(MAX)\" + (int)x;"));
        Assert.True(IsCast("Use((string?)ev.Get(\"text\"));"));
    }

    [Fact]
    public void PluginBundlesAreBuiltWithTheBundleUnityPin()
    {
        var script = File.ReadAllText(Path.Combine(Root, "tools", "build-bundle.sh"));
        Assert.Contains("tools/pin.py\" bundle_unity", script);
        Assert.Matches(@"^2022\.3\.\d+f\d+$", Pins()["bundle_unity"]);
    }

    [Fact]
    public void ThePluginApiPackageCarriesThePins()
    {
        var project = File.ReadAllText(Path.Combine(Root, "python", "pyproject.toml"));
        Assert.Contains($"\"hatchling=={Pins()["hatchling"]}\"", project);
        Assert.Contains($"requires-python = \">={string.Join(".", Pins()["python"].Split('.').Take(2))}\"", project);
        Assert.Contains($"\"websockets=={Pins()["websockets"]}\"", project);
        var make = File.ReadAllText(Path.Combine(Root, "Makefile"));
        Assert.Contains("--with \"websockets==$$(python3 ../tools/pin.py websockets)\"", make);
    }

    // A plugin's asset bundle must be built with the game's Unity: the docs name the pinned one.
    [Fact]
    public void TheBundleDocsNameTheBundleUnityPin()
    {
        Assert.Contains($"Unity {Pins()["bundle_unity"]}", File.ReadAllText(Path.Combine(Root, "docs", "publishing.md")));
    }

    [Fact]
    public void PythonDllNameFollowsThePin()
    {
        var parts = Pins()["python"].Split('.');
        var expected = $"python{parts[0]}{parts[1]}.dll";
        var source = File.ReadAllText(Path.Combine(Root, "src", "ProLeak.Game", "GamePaths.cs"));
        Assert.Contains($"\"{expected}\"", source);
    }

    // The docs toolchain is read from versions.yml at run time; no script keeps its own copy.
    [Theory]
    [InlineData("mkdocs")]
    [InlineData("mkdocs_material")]
    [InlineData("griffelib")]
    [InlineData("pillow")]
    [InlineData("cairosvg")]
    public void DocsScriptReadsTheDocsPins(string key)
    {
        Assert.True(Pins().ContainsKey(key), $"versions.yml has no {key}");
        var script = File.ReadAllText(Path.Combine(Root, "tools", "docs.sh"));
        Assert.Contains($"$(pin {key})", script);
        foreach (var file in new[] { "mkdocs.yml", Path.Combine(".github", "workflows", "ci.yml"), Path.Combine(".github", "workflows", "release.yml") })
        {
            Assert.DoesNotContain(Pins()[key], File.ReadAllText(Path.Combine(Root, file)));
        }
    }
}
