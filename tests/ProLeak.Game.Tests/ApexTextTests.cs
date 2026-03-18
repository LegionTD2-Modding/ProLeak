using System;
using ProLeak.Game.LocalServer;
using Xunit;

namespace ProLeak.Game.Tests;

public class ApexTextTests
{
    [Fact]
    public void TheReadyLineNamesWhoIsStillBuilding()
    {
        Assert.Equal("{\"apexId\":\"ready_button_status\",\"customStringDynamicOverrides\":[\"|c(ff4d4d):1|r, |c(4d4dff):2|r\"]}",
            ApexText.Ready(new[] { "|c(ff4d4d):1|r", "|c(4d4dff):2|r" }));
    }

    // With everyone ready the button shows the count alone, with no "waiting on" after it.
    [Fact]
    public void TheReadyLineIsEmptyOnceEveryoneIsReady()
    {
        Assert.Equal("", ApexText.Ready(Array.Empty<string>()));
    }
}
