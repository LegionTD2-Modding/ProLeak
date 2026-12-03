using System.Collections.Generic;
using System.Text;
using ProLeak.Core.Distribution;
using Xunit;

namespace ProLeak.Core.Tests;

public class GameRestartTests
{
    // How CommandLineToArgvW (and the C runtime Python starts with) splits a command line.
    private static List<string> Split(string line)
    {
        var args = new List<string>();
        var current = new StringBuilder();
        var quoted = false;
        var any = false;
        for (var i = 0; i < line.Length; i++)
        {
            var c = line[i];
            if (c == '\\')
            {
                var n = 0;
                while (i < line.Length && line[i] == '\\') { n++; i++; }
                if (i < line.Length && line[i] == '"')
                {
                    current.Append('\\', n / 2);
                    if (n % 2 == 1) { current.Append('"'); } else { quoted = !quoted; }
                }
                else
                {
                    current.Append('\\', n);
                    i--;
                }
                any = true;
            }
            else if (c == '"')
            {
                quoted = !quoted;
                any = true;
            }
            else if ((c == ' ' || c == '\t') && !quoted)
            {
                if (any) { args.Add(current.ToString()); }
                current.Clear();
                any = false;
            }
            else
            {
                current.Append(c);
                any = true;
            }
        }
        if (any) { args.Add(current.ToString()); }
        return args;
    }

    [Theory]
    [InlineData("plain")]
    [InlineData("")]
    [InlineData(@"C:\Program Files (x86)\Steam\steamapps\common\Legion TD 2\Legion TD 2.exe")]
    [InlineData(@"ends with a backslash\")]
    [InlineData(@"say ""hi""")]
    [InlineData(@"a\\""b")]
    [InlineData(@"\\server\share\")]
    [InlineData("tab\there")]
    public void AQuotedArgumentSplitsBackUnchanged(string arg) => Assert.Equal(new[] { arg }, Split(GameRestart.Quote(arg)));

    [Fact]
    public void APlainArgumentStaysUnquoted() => Assert.Equal("-screen-fullscreen", GameRestart.Quote("-screen-fullscreen"));

    [Fact]
    public void TheHelperGetsTheProcessThenTheGameAndItsArguments()
    {
        var game = @"C:\Steam\steamapps\common\Legion TD 2\Legion TD 2.exe";
        var line = GameRestart.Arguments(@"C:\Game\ProLeak\lib\proleak\_restart.py", 4242, game, new[] { "-popupwindow", "a b" });
        Assert.Equal(new[] { "-I", @"C:\Game\ProLeak\lib\proleak\_restart.py", "4242", game, "-popupwindow", "a b" }, Split(line));
    }
}
