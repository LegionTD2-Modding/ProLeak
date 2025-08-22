using ProLeak.Core.Ui;
using Xunit;

namespace ProLeak.Core.Tests;

public class GatewayInjectorTests
{
    private const string Tag = "<script src=\"proleak/bootstrap.js\"></script>";

    [Fact]
    public void InsertsBeforeTheLastBodyClose()
    {
        var html = "<html><body><script>var s='</body>';</script>\n</BODY></html>";
        var result = GatewayInjector.Inject(html, Tag)!;
        Assert.EndsWith(Tag + "\n</BODY></html>", result);
        Assert.Contains("var s='</body>'", result);
    }

    [Fact]
    public void NoBodyMeansNoInjection() => Assert.Null(GatewayInjector.Inject("<html></html>", Tag));
}
