using System;
using System.Diagnostics;

namespace ProLeak.Core.Runtime;

public interface IClock
{
    TimeSpan Now { get; }
}

public sealed class SystemClock : IClock
{
    private readonly Stopwatch _sw = Stopwatch.StartNew();
    public TimeSpan Now => _sw.Elapsed;
}
