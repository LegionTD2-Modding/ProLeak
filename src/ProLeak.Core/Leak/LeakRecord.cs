using System.Collections.Generic;

namespace ProLeak.Core.Leak;

public sealed class LeakRecord
{
    public LeakRecord(string channel, string name, string phase, bool cancelled,
        IReadOnlyDictionary<string, object?> fields, long utcTicks, long frame, long netTicks)
    {
        Channel = channel;
        Name = name;
        Phase = phase;
        Cancelled = cancelled;
        Fields = fields;
        UtcTicks = utcTicks;
        Frame = frame;
        NetTicks = netTicks;
    }

    public string Channel { get; }
    public string Name { get; }
    public string Phase { get; }
    public bool Cancelled { get; }
    public IReadOnlyDictionary<string, object?> Fields { get; }
    public long UtcTicks { get; }
    public long Frame { get; }
    public long NetTicks { get; }
    internal long Ticket { get; set; }
}
