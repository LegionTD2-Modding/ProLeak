using System.Linq;
using ProLeak.Core.Manifest;
using Xunit;

namespace ProLeak.Core.Tests;

public class ManifestTests
{
    private const string Good = @"
id: kidev.twitch-names
name: Twitch names
version: 1.2.0
author: kidev
description: Shows Twitch follower names above your units.
proleak: "">=0.1,<0.2""
entry: main.py
depends:
  - kidev.utils >=1.0
update:
  github: kidev/ltd2-twitch-names
settings:
  refresh_seconds: {type: int, min: 10, max: 600, default: 60, label: Refresh every}
  channel:         {type: string, default: """", label: Channel, subtitle: The Twitch channel name, help: Without the leading hash sign}
  style:           {type: choice, values: [small, large], default: small}
";

    private static ManifestResult Parse(string yaml, string folder = "kidev.twitch-names") =>
        ManifestParser.Parse(yaml, folder);

    [Fact]
    public void ParsesAFullManifest()
    {
        var r = Parse(Good);
        Assert.Empty(r.Errors);
        var m = r.Manifest!;
        Assert.Equal("kidev.twitch-names", m.Id);
        Assert.Equal("1.2.0", m.Version.ToString());
        Assert.Equal("main.py", m.Entry);
        Assert.Equal("kidev.utils", m.Depends.Single().Id);
        Assert.Equal("kidev/ltd2-twitch-names", m.UpdateGithub);
        Assert.Equal(new[] { "refresh_seconds", "channel", "style" }, m.Settings.Select(s => s.Key));
        Assert.Equal(60L, m.Settings[0].Default);
        Assert.Equal(("", "The Twitch channel name"), (m.Settings[0].Subtitle, m.Settings[1].Subtitle));
        Assert.Equal(("", "Without the leading hash sign"), (m.Settings[0].Help, m.Settings[1].Help));
    }

    [Fact]
    public void EntryDefaultsToMainPy()
    {
        var r = Parse("id: a.b\nname: A\nversion: 1.0.0\nauthor: x\nproleak: \">=0.1\"\n", "a.b");
        Assert.Empty(r.Errors);
        Assert.Equal("main.py", r.Manifest!.Entry);
    }

    [Theory]
    [InlineData("id: Bad_Id\n", "id")]
    [InlineData("id: a..b\n", "id")]
    [InlineData("id: a.b\nversion: one\n", "version")]
    [InlineData("id: a.b\nproleak: \"~1\"\n", "proleak")]
    [InlineData("id: a.b\nentry: ../evil.py\n", "entry")]
    [InlineData("id: a.b\nentry: sub/main.py\n", "entry")]
    [InlineData("id: a.b\ndepends: [\"x.y >=banana\"]\n", "depends[0]")]
    [InlineData("id: a.b\nsettings: {n: {type: int, min: 5, max: 1, default: 3}}\n", "settings.n")]
    [InlineData("id: a.b\nsettings: {n: {type: int, default: 99, max: 10}}\n", "settings.n")]
    [InlineData("id: a.b\nsettings: {c: {type: choice, values: [a], default: z}}\n", "settings.c")]
    [InlineData("id: a.b\nsettings: {c: {type: color, default: 1}}\n", "settings.c")]
    [InlineData("id: a.b\nunknown_key: 1\n", "unknown_key")]
    public void RefusesWithFieldAndReason(string yaml, string field)
    {
        var r = Parse(yaml, "a.b");
        Assert.Null(r.Manifest);
        Assert.Contains(r.Errors, e => e.Field == field && e.Reason.Length > 0);
    }

    [Fact]
    public void FolderMustMatchId()
    {
        var r = Parse(Good, "other-folder");
        Assert.Null(r.Manifest);
        Assert.Contains(r.Errors, e => e.Field == "id");
    }

    [Fact]
    public void MissingRequiredFieldsAreAllReported()
    {
        var r = Parse("id: a.b\n", "a.b");
        var fields = r.Errors.Select(e => e.Field).ToHashSet();
        Assert.Superset(new System.Collections.Generic.HashSet<string> { "name", "version", "author", "proleak" }, fields);
    }

    [Fact]
    public void BrokenYamlIsAnError()
    {
        var r = Parse("id: [unclosed\n", "a.b");
        Assert.Null(r.Manifest);
        Assert.Contains(r.Errors, e => e.Field == "(yaml)");
    }

    [Fact]
    public void IdLengthIsBounded()
    {
        var id = new string('a', 65);
        var r = Parse($"id: {id}\n", id);
        Assert.Contains(r.Errors, e => e.Field == "id");
    }

    [Fact]
    public void TheCoreIdIsReserved()
    {
        var refused = Parse("id: core\nname: C\nversion: 1.0.0\nauthor: x\nproleak: \">=0.1\"\n", "core");
        Assert.Null(refused.Manifest);
        Assert.Contains(refused.Errors, e => e.Field == "id" && e.Reason.Contains("reserved"));
        var allowed = Parse("id: core.tools\nname: C\nversion: 1.0.0\nauthor: x\nproleak: \">=0.1\"\n", "core.tools");
        Assert.NotNull(allowed.Manifest);
    }

    [Fact]
    public void AColorSettingTakesOnlyHexColors()
    {
        var r = Parse("id: a.b\nname: A\nversion: 1.0.0\nauthor: x\nproleak: \">=0.1\"\n" +
                      "settings:\n  tag_color: {type: color, default: \"#33ff33\", label: Tag color}\n", "a.b");
        var spec = r.Manifest!.Settings.Single(x => x.Key == "tag_color");
        Assert.Equal(SettingType.Color, spec.Type);
        Assert.True(spec.TryCoerce("#A0b1C2", out var ok, out _));
        Assert.Equal("#a0b1c2", ok);
        Assert.False(spec.TryCoerce("red", out _, out var why));
        Assert.Contains("#rrggbb", why);
        Assert.False(spec.TryCoerce("#12345", out _, out _));
        var bad = Parse("id: a.b\nname: A\nversion: 1.0.0\nauthor: x\nproleak: \">=0.1\"\n" +
                        "settings:\n  c: {type: color, default: blue}\n", "a.b");
        Assert.Null(bad.Manifest);
    }

    [Fact]
    public void DeeplyNestedYamlIsRefusedBeforeParsing()
    {
        var yaml = "id: a\nsettings: " + new string('[', 200) + new string(']', 200) + "\n";
        var r = Parse(yaml, "a");
        Assert.Null(r.Manifest);
        Assert.Contains("nested", Assert.Single(r.Errors).Reason);
    }

    [Fact]
    public void BracketsInQuotesAndCommentsDoNotCount()
    {
        var deep = new string('[', 200);
        var yaml = Good.Replace("description: Shows Twitch follower names above your units.",
            $"description: \"{deep}\"  # {deep}");
        Assert.Empty(Parse(yaml).Errors);
    }

    [Fact]
    public void AnApostropheInPlainTextCannotHideNesting()
    {
        var yaml = "id: a\nauthor: O'Brien\nsettings: " + new string('[', 200) + "\n";
        Assert.Contains("nested", Assert.Single(Parse(yaml, "a").Errors).Reason);
    }

    [Fact]
    public void AnOversizedManifestIsRefused()
    {
        var r = Parse(Good + "# " + new string('x', ManifestParser.MaxBytes) + "\n");
        Assert.Contains("larger", Assert.Single(r.Errors).Reason);
    }

    [Theory]
    [InlineData("icon.png")]
    [InlineData("art/Icon_64.JPG")]
    [InlineData("a/b/c.jpeg")]
    public void AnIconIsAPictureInsideThePluginFolder(string icon)
    {
        var r = Parse(Good + "icon: " + icon + "\n");
        Assert.Empty(r.Errors);
        Assert.Equal(icon, r.Manifest!.Icon);
    }

    [Theory]
    [InlineData("../icon.png")]
    [InlineData("art/../../x.png")]
    [InlineData("/etc/icon.png")]
    [InlineData("C:/icon.png")]
    [InlineData("icon.svg")]
    [InlineData("art\\icon.png")]
    [InlineData("https://example.com/icon.png")]
    [InlineData(".hidden.png")]
    public void AnIconOutsideTheFolderOrOfAnotherKindIsRefused(string icon)
    {
        var r = Parse(Good + "icon: '" + icon + "'\n");
        Assert.Null(r.Manifest);
        Assert.Contains(r.Errors, e => e.Field == "icon");
    }

    [Fact]
    public void AManifestWithoutAnIconHasNone()
    {
        Assert.Null(Parse(Good).Manifest!.Icon);
    }

    [Fact]
    public void ACardIsAPictureInsideThePluginFolder()
    {
        Assert.Equal("art/card.png", Parse(Good + "card: art/card.png\n").Manifest!.Card);
        Assert.Null(Parse(Good).Manifest!.Card);
    }

    [Theory]
    [InlineData("../card.png")]
    [InlineData("card.gif")]
    [InlineData("https://example.com/card.png")]
    public void ACardOutsideTheFolderOrOfAnotherKindIsRefused(string card)
    {
        var r = Parse(Good + "card: '" + card + "'\n");
        Assert.Null(r.Manifest);
        Assert.Contains(r.Errors, e => e.Field == "card");
    }
}
