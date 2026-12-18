using System.Linq;
using ProLeak.Core.Curated;
using ProLeak.Core.Ui;
using Xunit;

namespace ProLeak.Core.Tests;

public class WaveSignalsTests
{
    private static WaveSignals.Message? Click(WaveSignal signal, int wave, int shown, int next) =>
        WaveSignals.For(signal, wave, shown, next, "icons/W.png", "wave_description_id");

    [Fact]
    public void ASendOnTheNextWaveIsTheGamesSendNow()
    {
        var m = Click(WaveSignal.Send, 5, 5, 5)!.Value;
        Assert.Equal("{\"apexId\":\"wants_to_send_now\",\"customStringDynamicOverrides\":[\"icons/W.png\",\"wave_description_id\"]}", m.Text);
        Assert.Equal("Alert", m.Type);
    }

    [Fact]
    public void ASendOnAWaveOfThePingWheelIsTheGamesOwnSignal()
    {
        var m = Click(WaveSignal.Send, 14, 5, 5)!.Value;
        Assert.Equal(new[] { "14", "icons/W.png", "wave_description_id" }, Signal.Parse(m.Text)!.Args);
        Assert.Equal("wants_to_send_on_wave", Signal.Parse(m.Text)!.Key);
        Assert.Equal("Affirmative", m.Type);
    }

    [Fact]
    public void ASendPastThePingWheelIsALineOfChat()
    {
        var m = Click(WaveSignal.Send, 15, 5, 5)!.Value;
        Assert.Equal(("I want to send on wave 15", "Standard"), (m.Text, m.Type));
    }

    [Theory]
    [InlineData(7, 5, true)]   // Two after the wave shown: the top bar has it.
    [InlineData(8, 5, false)]
    [InlineData(5, 1, true)]   // The bar starts at wave 1: five waves from there.
    [InlineData(6, 1, false)]
    public void AnExpectedSendIsTheGamesSignalOnTheWavesItsBarShows(int wave, int shown, bool games)
    {
        var m = Click(WaveSignal.Expect, wave, shown, shown)!.Value;
        Assert.Equal(games, Signal.IsSignal(m.Text));
        Assert.Equal(games ? "ExpectingSend" : "Standard", m.Type);
        if (!games) { Assert.Equal("I expect a send on wave " + wave, m.Text); }
    }

    [Fact]
    public void SavingOnAWaveIsALineOfChat()
    {
        var m = Click(WaveSignal.Save, 8, 5, 5)!.Value;
        Assert.Equal(("Let's start saving on wave 8", "Standard"), (m.Text, m.Type));
    }

    [Theory]
    [InlineData(4, 5, 5)]
    [InlineData(5, 5, 6)]   // Wave 5 is being fought.
    [InlineData(0, 1, 1)]
    [InlineData(22, 21, 22)]
    [InlineData(3, 1, 0)]
    public void AWaveFoughtOrUnknownSignalsNothing(int wave, int shown, int next)
    {
        foreach (var signal in new[] { WaveSignal.Send, WaveSignal.Expect, WaveSignal.Save }) { Assert.Null(Click(signal, wave, shown, next)); }
    }

    [Fact]
    public void TheLastWaveIsTheNextSuddenDeath()
    {
        Assert.Equal("wants_to_send_now", Signal.Parse(Click(WaveSignal.Send, 21, 21, 23)!.Value.Text)!.Key);
        Assert.Equal("I expect a send on wave 23", Click(WaveSignal.Expect, 21, 21, 23)!.Value.Text);
    }

    [Fact]
    public void EveryMessageIsReadBackAsItWasMeant()
    {
        foreach (var signal in new[] { WaveSignal.Send, WaveSignal.Expect, WaveSignal.Save })
        {
            foreach (var wave in Enumerable.Range(3, 19)) { Assert.Equal((signal, wave), WaveSignals.Read(Click(signal, wave, 3, 3)!.Value.Text, 3)); }
        }
    }

    [Theory]
    [InlineData("wants_to_send_on_wave", new[] { "9", "i", "d" }, WaveSignal.Send, 9)]
    [InlineData("is_thinking_about_sending_on", new[] { "i", "9" }, WaveSignal.Send, 9)]
    [InlineData("is_expecting_a_send_on", new[] { "i", "9" }, WaveSignal.Expect, 9)]
    [InlineData("wants_to_send_now", new[] { "i", "d" }, WaveSignal.Send, 4)]
    [InlineData("wants_to_power_send", new string[0], WaveSignal.Send, 4)]
    [InlineData("wants_to_hire", new[] { "i", "|proper(x)", "" }, WaveSignal.Send, 4)]
    [InlineData("wants_player_to_hire", new[] { "p", "i", "d" }, WaveSignal.Send, 4)]
    [InlineData("wants_to_save_mythium", new string[0], WaveSignal.Save, 4)]
    public void TheGamesSignalsAreRead(string key, string[] args, WaveSignal signal, int wave) =>
        Assert.Equal((signal, wave), WaveSignals.Read(Signal.Render(key, args), 4));

    [Theory]
    [InlineData("let's start saving on wave 12")]
    [InlineData("Lets start saving on wave 12.")]
    public void ATypedLineIsRead(string line) => Assert.Equal((WaveSignal.Save, 12), WaveSignals.Read(line, 4));

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("send on wave 12")]
    [InlineData("I want to send on wave 12 or 13")]
    [InlineData("I want to send on wave 0")]
    [InlineData("{\"apexId\":\"ping_my_gold\",\"customStringDynamicOverrides\":[\"12\"]}")]
    [InlineData("{\"apexId\":\"wants_to_send_on_wave\",\"customStringDynamicOverrides\":[]}")]
    [InlineData("{\"apexId\":\"wants_to_send_on_wave\",\"customStringDynamicOverrides\":[\"x\"]}")]
    [InlineData("{\"apexId\":\"wants_to_income_send\",\"customStringDynamicOverrides\":[]}")]
    public void OtherMessagesSayNothing(string? text) => Assert.Null(WaveSignals.Read(text, 4));
}
