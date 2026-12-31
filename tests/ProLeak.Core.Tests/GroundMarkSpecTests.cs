using System;
using System.Collections.Generic;
using ProLeak.Core.Ui;
using Xunit;

namespace ProLeak.Core.Tests;

public class GroundMarkSpecTests
{
    private static string Share(string file) => "proleak/ground/tally/" + file;

    [Fact]
    public void APlaceIsAMapPointAndASizeWithinBounds()
    {
        Assert.Null(GroundMarkSpec.Place(10, -20, 4, 1, 0.5));
        Assert.NotNull(GroundMarkSpec.Place(double.NaN, 0, 4, 1, 1));
        Assert.NotNull(GroundMarkSpec.Place(0, 0, 0, 1, 1));
        Assert.NotNull(GroundMarkSpec.Place(0, 0, 4, 65, 1));
        Assert.NotNull(GroundMarkSpec.Place(0, 0, 4, 1, 1.5));
        Assert.NotNull(GroundMarkSpec.Place(0, 0, 4, 1, double.NaN));
    }

    [Fact]
    public void ATextKeepsItsTextAColourAndASize()
    {
        var (data, error) = GroundMarkSpec.Data("text", "{\"text\":\"<b>hi</b>\",\"color\":\"#FFD700\",\"size\":1.5}", Share);
        Assert.Null(error);
        Assert.Equal("<b>hi</b>", data!["text"]);
        Assert.Equal("#ffd700", data["color"]);
        Assert.Equal(1.5, data["size"]);
        Assert.NotNull(GroundMarkSpec.Data("text", "{\"text\":\"x\",\"color\":\"red\"}", Share).Error);
        Assert.NotNull(GroundMarkSpec.Data("text", "{\"text\":\"" + new string('x', 201) + "\"}", Share).Error);
        Assert.NotNull(GroundMarkSpec.Data("text", "{\"text\":\"x\",\"size\":9}", Share).Error);
        Assert.NotNull(GroundMarkSpec.Data("text", "{}", Share).Error);
        Assert.NotNull(GroundMarkSpec.Data("arrow", "{\"text\":\"x\"}", Share).Error);
    }

    [Fact]
    public void AnImageIsAGameImageOrAFileThePluginShares()
    {
        Assert.Equal("hud/img/icons/Crab.png", GroundMarkSpec.Data("image", "{\"image\":\"icons/Crab.png\"}", Share).Data!["src"]);
        Assert.Equal("proleak/ground/tally/pics/a.png", GroundMarkSpec.Data("image", "{\"file\":\"pics/a.png\"}", Share).Data!["src"]);
        Assert.NotNull(GroundMarkSpec.Data("image", "{\"image\":\"../../x.png\"}", Share).Error);
        Assert.NotNull(GroundMarkSpec.Data("image", "{\"image\":\"icons/x.svg\\\"><script>\"}", Share).Error);
        Assert.Equal("no such file",
            GroundMarkSpec.Data("image", "{\"file\":\"x.png\"}", _ => throw new ArgumentException("no such file")).Error);
    }

    [Fact]
    public void ABoardHasTitlesAndRowsOfCellsWithinBounds()
    {
        var (data, error) = GroundMarkSpec.Data("board", "{\"columns\":[\"Name\",\"Gold\"],\"rows\":[[\"a\",{\"text\":12,\"color\":\"#00ff00\"}],[null]]}", Share);
        Assert.Null(error);
        Assert.Equal(new List<object?> { "Name", "Gold" }, data!["columns"]);
        var rows = Assert.IsType<List<object?>>(data["rows"]);
        var first = Assert.IsType<List<object?>>(rows[0]);
        var gold = Assert.IsType<Dictionary<string, object?>>(first[1]);
        Assert.Equal("12", gold["text"]);
        Assert.Equal("#00ff00", gold["color"]);
        Assert.NotNull(GroundMarkSpec.Data("board", "{\"columns\":[]}", Share).Error);
        Assert.NotNull(GroundMarkSpec.Data("board", "{\"columns\":[\"a\"],\"rows\":[[\"" + new string('x', 41) + "\"]]}", Share).Error);
        Assert.NotNull(GroundMarkSpec.Data("board", "{\"columns\":[\"a\"],\"rows\":[\"not a row\"]}", Share).Error);
        var many = "[" + string.Join(",", System.Linq.Enumerable.Repeat("[\"x\"]", 25)) + "]";
        Assert.NotNull(GroundMarkSpec.Data("board", "{\"columns\":[\"a\"],\"rows\":" + many + "}", Share).Error);
    }

    [Fact]
    public void ALineRunsFromAUnitOrAPointToAnotherOrToTheTarget()
    {
        var (data, error) = GroundMarkSpec.Data("line", "{\"from\":{\"unit\":12},\"to\":{\"target\":true},\"color\":\"#FFCC00\"}", Share);
        Assert.Null(error);
        Assert.Equal(Convert.ToInt16(12), Assert.IsType<Dictionary<string, object?>>(data!["from"])["unit"]);
        Assert.Equal(true, Assert.IsType<Dictionary<string, object?>>(data["to"])["target"]);
        Assert.Equal("#ffcc00", data["color"]);
        var (point, _) = GroundMarkSpec.Data("line", "{\"from\":{\"x\":1.5,\"z\":-2},\"to\":{\"unit\":3}}", Share);
        Assert.Equal(1.5, Assert.IsType<Dictionary<string, object?>>(point!["from"])["x"]);
        Assert.Equal(Convert.ToInt16(3), Assert.IsType<Dictionary<string, object?>>(point["to"])["unit"]);
    }

    [Fact]
    public void ALineMayEndAtTheMouseAndGoAroundTheWalls()
    {
        var (data, error) = GroundMarkSpec.Data("line", "{\"from\":{\"unit\":12},\"to\":{\"mouse\":true},\"walls\":true}", Share);
        Assert.Null(error);
        Assert.Equal(true, Assert.IsType<Dictionary<string, object?>>(data!["to"])["mouse"]);
        Assert.Equal(true, data["walls"]);
        var (straight, _) = GroundMarkSpec.Data("line", "{\"from\":{\"unit\":12},\"to\":{\"unit\":3}}", Share);
        Assert.Equal(false, straight!["walls"]);
    }

    [Fact]
    public void ALineWithoutTwoEndsOrWithTheTargetFirstIsRefused()
    {
        Assert.NotNull(GroundMarkSpec.Data("line", "{\"from\":{\"mouse\":true},\"to\":{\"unit\":1}}", Share).Error);
        Assert.NotNull(GroundMarkSpec.Data("line", "{\"from\":{\"unit\":1},\"to\":{\"mouse\":false}}", Share).Error);
        Assert.NotNull(GroundMarkSpec.Data("line", "{\"from\":{\"unit\":1}}", Share).Error);
        Assert.NotNull(GroundMarkSpec.Data("line", "{\"from\":{\"target\":true},\"to\":{\"unit\":1}}", Share).Error);
        Assert.NotNull(GroundMarkSpec.Data("line", "{\"from\":{\"unit\":-1},\"to\":{\"unit\":1}}", Share).Error);
        Assert.NotNull(GroundMarkSpec.Data("line", "{\"from\":{\"x\":1},\"to\":{\"unit\":1}}", Share).Error);
        Assert.NotNull(GroundMarkSpec.Data("line", "{\"from\":{\"unit\":1},\"to\":{\"x\":\"a\",\"z\":1}}", Share).Error);
        Assert.NotNull(GroundMarkSpec.Data("line", "{\"from\":{\"unit\":1},\"to\":{\"unit\":2},\"color\":\"red\"}", Share).Error);
    }
}
