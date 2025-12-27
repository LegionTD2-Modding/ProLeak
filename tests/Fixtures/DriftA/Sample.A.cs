namespace Fixtures;

public partial class Sample
{
    public int a;
    public string b = "";

    public int Body() => a + 1;

    public int Sig(int v) => v;
}
