namespace Fixtures;

// Declared before the shared sources so every token after it is numbered differently.
public class Extra
{
    public int x;
    public int y;

    public int One() => x + y;

    public string Two() => "two" + x;
}
