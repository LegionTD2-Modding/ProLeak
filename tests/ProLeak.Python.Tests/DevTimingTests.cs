using Python.Runtime;
using Xunit;

namespace ProLeak.Python.Tests;

[Collection("python")]
public class DevTimingTests
{
    private readonly PythonFixture _f;

    public DevTimingTests(PythonFixture f) => _f = f;

    private bool Measuring() => _f.Main.Run(() => _f.Host.Run(() =>
        PythonEngine.Eval("__import__('proleak._runtime', fromlist=['timing']).timing() is not None").As<bool>()));

    // Developer mode measures each plugin's time; turned off, nothing is measured.
    [Fact]
    public void DeveloperModeTurnsThePluginTimeMeasureOnAndOff()
    {
        var was = _f.Runtime.Config.Dev;
        try
        {
            _f.Main.Run(() => _f.Runtime.SetDev(true));
            Assert.True(Measuring());
            _f.Main.Run(() => _f.Runtime.SetDev(false));
            Assert.False(Measuring());
        }
        finally { _f.Main.Run(() => _f.Runtime.SetDev(was)); }
    }
}
