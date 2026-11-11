using ProLeak.Core.Logging;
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

    // Developer mode measures each plugin's time and writes every log line; turned off, nothing is
    // measured and only errors are written.
    [Fact]
    public void DeveloperModeTurnsThePluginTimeMeasureAndTheFullLogOnAndOff()
    {
        var was = _f.Runtime.Config.Dev;
        try
        {
            _f.Main.Run(() => _f.Runtime.SetDev(true));
            Assert.True(Measuring());
            Assert.Equal(LogLevel.Debug, _f.Log.Least);
            _f.Main.Run(() => _f.Runtime.SetDev(false));
            Assert.False(Measuring());
            Assert.Equal(LogLevel.Error, _f.Log.Least);
        }
        finally
        {
            _f.Main.Run(() => _f.Runtime.SetDev(was));
            _f.Log.Least = LogLevel.Debug;
        }
    }
}
