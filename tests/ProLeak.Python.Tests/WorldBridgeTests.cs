using System;
using System.Threading.Tasks;
using ProLeak.Core.Events;
using Xunit;

namespace ProLeak.Python.Tests;

[Collection("python")]
public class WorldBridgeTests
{
    private readonly PythonFixture _f;
    public WorldBridgeTests(PythonFixture f) => _f = f;

    [Fact]
    public void GameDataComesFromTheGameOnTheMainThread()
    {
        Assert.Equal("[\"peewee_unit_id\"]", _f.Main.Run(() => _f.Runtime.Bridge.DataIdsJson("units")));
        Assert.Equal("{\"name\":\"Peewee\"}", _f.Main.Run(() => _f.Runtime.Bridge.DataJson("units", "peewee_unit_id")));
        Assert.Equal("null", _f.Main.Run(() => _f.Runtime.Bridge.DataJson("units", "nope")));
        Assert.Throws<WrongThreadException>(() => Task.Run(() => _f.Runtime.Bridge.DataJson("units", "x")).GetAwaiter().GetResult());
    }

    [Fact]
    public void WorldJsonComesFromTheGameOnTheMainThread()
    {
        _f.Game.World = "{\"frame\":3}";
        Assert.Equal("{\"frame\":3}", _f.Main.Run(() => _f.Runtime.Bridge.WorldJson()));
        _f.Game.World = null;
        Assert.Equal("null", _f.Main.Run(() => _f.Runtime.Bridge.WorldJson()));
        Assert.Throws<WrongThreadException>(() => Task.Run(() => _f.Runtime.Bridge.WorldJson()).GetAwaiter().GetResult());
    }

    [Fact]
    public void WorldStampComesFromTheGameOnTheMainThread()
    {
        _f.Game.Stamp = 4096;
        Assert.Equal(4096, _f.Main.Run(() => _f.Runtime.Bridge.WorldStamp()));
        Assert.Throws<WrongThreadException>(() => Task.Run(() => _f.Runtime.Bridge.WorldStamp()).GetAwaiter().GetResult());
    }
}
