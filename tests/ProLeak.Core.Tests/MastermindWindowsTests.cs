using System;
using ProLeak.Core.Requests;
using Xunit;

namespace ProLeak.Core.Tests;

public class MastermindWindowsTests
{
    private static readonly string[] Window = { "greed_mastermind_id", "lock_in_mastermind_id", "megamind_mastermind_id" };

    [Fact]
    public void BeforeAnyWindowNothingIsOffered()
    {
        var windows = new MastermindWindows<string[]>();
        Assert.Throws<InvalidOperationException>(() => windows.Offered(w => w));
        Assert.Equal(1, windows.LockInPicks(() => 1));
    }

    [Fact]
    public void TheOpenWindowOffersItsPlaystyles()
    {
        var windows = new MastermindWindows<string[]>();
        windows.Opened(Window);
        Assert.Same(Window, windows.Window);
        Assert.Equal(Window, windows.Offered(w => w));
        Assert.Equal(2, windows.LockInPicks(() => 2));
    }

    [Fact]
    public void ALockInPromptOffersLockInAloneWithItsCount()
    {
        var windows = new MastermindWindows<string[]>();
        windows.Opened(Window);
        windows.Prompted(2);
        Assert.Equal(new[] { "lock_in_mastermind_id" }, windows.Offered(w => w));
        Assert.Equal(2, windows.LockInPicks(() => 1));
    }

    [Fact]
    public void ANewWindowClosesThePrompt()
    {
        var windows = new MastermindWindows<string[]>();
        windows.Prompted(2);
        windows.Opened(Window);
        Assert.Equal(Window, windows.Offered(w => w));
        Assert.Equal(1, windows.LockInPicks(() => 1));
    }

    [Fact]
    public void TheGameEndForgetsBoth()
    {
        var windows = new MastermindWindows<string[]>();
        windows.Opened(Window);
        windows.Prompted(2);
        windows.Ended();
        Assert.Null(windows.Window);
        Assert.Throws<InvalidOperationException>(() => windows.Offered(w => w));
        Assert.Equal(1, windows.LockInPicks(() => 1));
    }
}
