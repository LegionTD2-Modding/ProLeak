using System;
using System.Collections.Generic;
using ProLeak.Core.Events;

namespace ProLeak.Core.Requests;

/// <summary>
/// The check of one request this client sends, built on its first edit. Each edit goes to a view
/// of the message, <see cref="Dependants"/> keeps linked fields in step, and <see cref="Refusal"/>
/// judges the request as it would be: one this client could have sent by clicking now, or the
/// reason it could not. The message changes only when the check passes.
/// </summary>
public abstract class RequestCheck : IRequestChecker
{
    private readonly string _event;

    protected RequestCheck(string ev, IEventPayload message, IRequestFacts facts)
    {
        _event = ev;
        Facts = facts;
    }

    protected IRequestFacts Facts { get; }

    public void Write(IEventPayload message, string field, Action<IEventPayload> write)
    {
        if (Facts.Off is { } off) { throw new EditRefusedException(_event, field, off); }
        var after = new RequestView(message);
        write(after);
        string? refusal;
        try
        {
            Dependants(after, field);
            refusal = Refusal(after);
        }
        catch (Exception e) when (e is InvalidOperationException or KeyNotFoundException or IndexOutOfRangeException
            or ArgumentException or NullReferenceException or InvalidCastException or System.Reflection.TargetInvocationException)
        {
            refusal = "game state unavailable";
        }
        if (refusal != null) { throw new EditRefusedException(_event, field, refusal); }
        after.Commit();
    }

    /// <summary>Writes the fields that follow an edited one, such as an upgrade's level after its research.</summary>
    protected virtual void Dependants(RequestView after, string field) { }

    /// <summary>Why this client could not have sent the request as it would be, or null.</summary>
    protected abstract string? Refusal(RequestView after);
}
