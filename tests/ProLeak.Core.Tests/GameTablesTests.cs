using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using System.Text.Json;
using ProLeak.Core.Recording;
using Xunit;

namespace ProLeak.Core.Tests;

public class GameTablesTests
{
    private static readonly Dictionary<string, string> Files = new()
    {
        ["units.xml"] = """
            <units>
              <unit id="proton_unit_id"><name>text:::Proton</name><cost>int:::20</cost><iconpath>icon_texture:::Icons/Proton.png</iconpath><unitclass>preset:::ai_fighter</unitclass><legion>legion_id:::element_legion_id</legion></unit>
              <!-- a comment -->
              <unit id="crab_unit_id"><unitclass>preset:::ai_creature</unitclass><name>text:::Crab</name><mythiumcost>int:::15</mythiumcost><iconpath>icon_texture:::Icons/Crab.png</iconpath></unit>
            </units>
            """,
        ["buffs.xml"] = """
            <buffs>
              <buff id="slow_buff_id"><name>text:::Slow</name><iconpath>icon_texture:::Icons/Slow.png</iconpath><tooltip>paragraph:::Moves |c(ffcc00):20%|r slower&lt;br&gt;than |img(Icons/X.png)others</tooltip><bufftype>preset:::buff_negative</bufftype></buff>
              <buff id="vampire_buff_id"><name>text:::Vampire</name><bufftype>preset:::buff_positive</bufftype></buff>
            </buffs>
            """,
        ["abilities.xml"] = """
            <abilities>
              <ability id="other_ability_id"/>
              <ability id="villainy_ability_id"/>
              <ability id="villainy_ranged_ability_id"/>
              <ability id="villain_ability_id"><linkedabilities>ability_list:::ability_id:::villainy_ability_id,ability_id:::missing_ability_id</linkedabilities><casterbuff>buff_id:::vampire_buff_id</casterbuff></ability>
            </abilities>
            """,
        ["powerups.xml"] = """
            <powerups>
              <powerup id="villain_powerup_id"><name>text:::Villain</name><iconpath>icon_texture:::Icons/Villain.png</iconpath><tooltip>paragraph:::Steals life</tooltip><powerupfighterability>ability_id:::Villain_ability_id</powerupfighterability></powerup>
              <powerup id="transmute_powerup_id"><name>text:::Transmute</name><powerupfighterability>ability_id:::</powerupfighterability></powerup>
            </powerups>
            """,
        ["researches.xml"] = "<researches><research id=\"king_attack_research_id\"><name>text:::King Attack</name><mythiumcost>int:::20</mythiumcost></research></researches>",
        ["masterminds.xml"] = "<masterminds><mastermind id=\"yolo_mastermind_id\"><name>text:::Yolo</name></mastermind></masterminds>",
        ["legions.xml"] = "<legions><legion id=\"mech_legion_id\"><name>text:::Mech</name></legion></legions>",
        ["waves.xml"] = "<waves><wave id=\"level1_wave_id\"><levelnum>int:::1</levelnum><unit>unit_id:::crab_unit_id</unit><amount>int:::12</amount><name>text:::Crabs</name></wave></waves>",
        ["floorplan.json"] = """
            {"GroundData":[
              {"Name":"Lane1","BottomLeftX":8,"BottomLeftZ":77.5,"TopRightX":17,"TopRightZ":91.5,"IsRegion":true},
              {"Name":"Rock","BottomLeftX":0,"BottomLeftZ":0,"TopRightX":1,"TopRightZ":1,"IsRegion":false}]}
            """,
    };

    private static MemoryStream Archive(IEnumerable<KeyValuePair<string, string>> files)
    {
        var bytes = new MemoryStream();
        using (var zip = new ZipArchive(bytes, ZipArchiveMode.Create, leaveOpen: true))
        {
            foreach (var (name, text) in files)
            {
                using var w = new StreamWriter(zip.CreateEntry(name).Open(), new UTF8Encoding(false));
                w.Write(text);
            }
        }
        bytes.Position = 0;
        return bytes;
    }

    private static JsonElement Tables() => JsonDocument.Parse(GameTables.Read(Archive(Files), "legiontd2", "26.12a")).RootElement;

    [Fact]
    public void ARowsPlaceInItsFileIsItsNumber()
    {
        var t = Tables();
        Assert.Equal("26.12a", t.GetProperty("game_version").GetString());
        Assert.Equal(new[] { "proton_unit_id", "crab_unit_id" }, t.GetProperty("units").EnumerateArray().Select(u => u.GetProperty("id").GetString()));
        var proton = t.GetProperty("units")[0];
        Assert.Equal("Proton", proton.GetProperty("name").GetString());
        Assert.Equal("Icons/Proton.png", proton.GetProperty("icon").GetString());
        Assert.Equal("ai_fighter", proton.GetProperty("class").GetString());
        Assert.Equal("element_legion_id", proton.GetProperty("legion").GetString());
        Assert.Equal(new[] { 0, 15 }, t.GetProperty("units").EnumerateArray().Select(u => u.GetProperty("mythium").GetInt32()));
        Assert.Equal(20, t.GetProperty("researches")[0].GetProperty("mythium").GetInt32());
        var wave = t.GetProperty("waves")[0];
        Assert.Equal((1, "crab_unit_id", 12), (wave.GetProperty("number").GetInt32(), wave.GetProperty("unit").GetString(), wave.GetProperty("amount").GetInt32()));
    }

    [Fact]
    public void TextsLoseTheGamesCodes()
    {
        var slow = Tables().GetProperty("buffs")[0];
        Assert.Equal("Moves 20% slower than others", slow.GetProperty("tooltip").GetString());
        Assert.False(slow.GetProperty("good").GetBoolean());
    }

    [Fact]
    public void ASpellNamesTheAbilitiesAndTheBuffItLeavesOnAFighter()
    {
        var spells = Tables().GetProperty("spells");
        // The linked ability, and its ranged form.
        Assert.Equal(new[] { 1, 2 }, spells[0].GetProperty("marks").EnumerateArray().Select(m => m.GetInt32()));
        Assert.Equal(1, spells[0].GetProperty("buff").GetInt32());
        Assert.Empty(spells[1].GetProperty("marks").EnumerateArray());
        Assert.Equal(-1, spells[1].GetProperty("buff").GetInt32());
    }

    [Fact]
    public void OnlyRegionsAreKept()
    {
        var regions = Tables().GetProperty("regions");
        Assert.Equal(new[] { "Lane1" }, regions.EnumerateObject().Select(r => r.Name));
        Assert.Equal(new[] { 8, 77.5, 17, 91.5 }, regions.GetProperty("Lane1").EnumerateArray().Select(v => v.GetDouble()));
    }

    [Fact]
    public void PackedTablesInflateToTheSameText()
    {
        var bytes = Convert.FromBase64String(GameTables.Pack("{\"a\":1}"));
        using var inflate = new DeflateStream(new MemoryStream(bytes), CompressionMode.Decompress);
        Assert.Equal("{\"a\":1}", new StreamReader(inflate).ReadToEnd());
    }

    [Theory]
    [InlineData("units.xml")]
    [InlineData("floorplan.json")]
    public void AMapWithoutAFileOrWithABrokenOneIsRefused(string file)
    {
        Assert.Throws<InvalidDataException>(() => GameTables.Read(Archive(Files.Where(f => f.Key != file)), "legiontd2", ""));
        var broken = new Dictionary<string, string>(Files) { [file] = "<a" };
        Assert.Throws<InvalidDataException>(() => GameTables.Read(Archive(broken), "legiontd2", ""));
    }

    [Fact]
    public void AMapsNameReachesNoOtherFolder()
    {
        var folder = Directory.CreateTempSubdirectory().FullName;
        File.WriteAllBytes(Path.Combine(folder, "legiontd2.zip"), Archive(Files).ToArray());
        var maps = Directory.CreateDirectory(Path.Combine(folder, "maps")).FullName;
        Assert.Throws<InvalidDataException>(() => GameTables.ReadPacked(maps, "../legiontd2", ""));
        Assert.Throws<InvalidDataException>(() => GameTables.ReadPacked(maps, "", ""));
        Assert.NotEmpty(GameTables.ReadPacked(folder, "legiontd2", ""));
    }

    [Fact]
    public void AHeaderCarriesTablesOnlyWhenItHasSome()
    {
        Assert.Equal("QUJD", DemoFormat.ParseHeader(DemoFormat.HeaderJson(new DemoHeader { Tables = "QUJD" })).Tables);
        Assert.DoesNotContain("tables", DemoFormat.HeaderJson(new DemoHeader()));
        Assert.Equal("", DemoFormat.ParseHeader(DemoFormat.HeaderJson(new DemoHeader())).Tables);
    }

    private static string Temp() => Path.Combine(Directory.CreateTempSubdirectory().FullName, "game.ltd2demo");

    private static DemoHeader HeaderOf(string path)
    {
        using var reader = DemoReader.Open(File.OpenRead(path));
        Assert.Single(reader.Records());
        Assert.False(reader.Cut);
        return reader.Header;
    }

    [Fact]
    public void ARecordingGetsTheTablesOfItsMap()
    {
        var path = Temp();
        var session = new RecordingSession(dev: false) { Tables = map => map == "legiontd2_2v2" ? "QUJD" : "" };
        session.Welcome("g1", path, new DemoHeader());
        session.Add("Any", new DemoRecord { Tag = 2, Subject = 1, Payload = new byte[] { 1 } });
        session.Map("legiontd2_2v2");
        session.End();
        Assert.True(session.Wait(TimeSpan.FromSeconds(10)));
        Assert.Equal("QUJD", HeaderOf(path).Tables);
    }

    [Theory]
    [InlineData("", "TkVX")]
    [InlineData("T0xE", "T0xE")]
    public void ASharedCopyAddsTablesAndKeepsRecordedOnes(string recorded, string shared)
    {
        var (from, to) = (Temp(), Temp());
        var header = new DemoHeader { Map = "legiontd2", Tables = recorded };
        var w = new DemoWriter(from, header, background: false);
        w.Add(new DemoRecord { Tag = 2, Subject = 1, Payload = new byte[] { 1 } });
        w.Close(new DemoFooter());
        DemoShare.Copy(from, to, SharePlan.Of(header, Array.Empty<string?>(), ShareKeeps.Default), _ => null, map => map == "legiontd2" ? "TkVX" : "");
        Assert.Equal(shared, HeaderOf(to).Tables);
    }

    // The game's own maps, where the game is installed.
    [Fact]
    public void TheInstalledMapsReadWhole()
    {
        var maps = Path.Combine(Environment.GetEnvironmentVariable("LTD2_DIR") ?? Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".local/share/Steam/steamapps/common/Legion TD 2"),
            "Legion TD 2_Data", "StreamingAssets", "Maps");
        foreach (var map in new[] { "legiontd2", "legiontd2_2v2" }.Where(m => File.Exists(Path.Combine(maps, m + ".zip"))))
        {
            using var inflate = new DeflateStream(new MemoryStream(Convert.FromBase64String(GameTables.ReadPacked(maps, map, "26.12a"))), CompressionMode.Decompress);
            var t = JsonDocument.Parse(inflate).RootElement;
            Assert.True(t.GetProperty("units").GetArrayLength() > 200);
            Assert.True(t.GetProperty("regions").TryGetProperty("Lane5", out _));
            Assert.Contains(t.GetProperty("spells").EnumerateArray(), s => s.GetProperty("marks").GetArrayLength() > 0);
            Assert.Equal(21, t.GetProperty("waves").EnumerateArray().Max(w => w.GetProperty("number").GetInt32()));
        }
    }
}
