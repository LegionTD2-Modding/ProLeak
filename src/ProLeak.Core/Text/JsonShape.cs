using System.Collections.Generic;

namespace ProLeak.Core.Text;

/// <summary>
/// Checks that text is exactly one strict JSON value no deeper than a limit, without recursion.
/// Run it before handing text to YamlDotNet, which also accepts YAML and recurses per level.
/// </summary>
public static class JsonShape
{
    public const int MaxDepth = 64;

    private enum Expect { Value, ValueOrEnd, Key, KeyOrEnd, Colon, CommaOrEnd }

    /// <summary>Null when <paramref name="json"/> is valid, else the reason.</summary>
    public static string? Check(string json, int maxDepth = MaxDepth)
    {
        var stack = new Stack<char>();
        var expect = Expect.Value;
        var done = false;
        var i = 0;
        while (true)
        {
            while (i < json.Length && (json[i] == ' ' || json[i] == '\t' || json[i] == '\n' || json[i] == '\r')) { i++; }
            if (i >= json.Length) { break; }
            if (done) { return $"text after the JSON value at {i}"; }
            var c = json[i];
            switch (expect)
            {
                case Expect.Value:
                case Expect.ValueOrEnd:
                    if (expect == Expect.ValueOrEnd && c == ']')
                    {
                        i++;
                        stack.Pop();
                        AfterValue();
                        break;
                    }
                    if (c == '{' || c == '[')
                    {
                        if (stack.Count >= maxDepth) { return $"nested deeper than {maxDepth}"; }
                        stack.Push(c);
                        i++;
                        expect = c == '{' ? Expect.KeyOrEnd : Expect.ValueOrEnd;
                        break;
                    }
                    if (!Scalar(json, ref i)) { return $"invalid value at {i}"; }
                    AfterValue();
                    break;
                case Expect.Key:
                case Expect.KeyOrEnd:
                    if (expect == Expect.KeyOrEnd && c == '}')
                    {
                        i++;
                        stack.Pop();
                        AfterValue();
                        break;
                    }
                    if (c != '"' || !String(json, ref i)) { return $"expected a string key at {i}"; }
                    expect = Expect.Colon;
                    break;
                case Expect.Colon:
                    if (c != ':') { return $"expected ':' at {i}"; }
                    i++;
                    expect = Expect.Value;
                    break;
                case Expect.CommaOrEnd:
                    var top = stack.Peek();
                    if (c == ',')
                    {
                        i++;
                        expect = top == '{' ? Expect.Key : Expect.Value;
                        break;
                    }
                    if ((top == '{' && c == '}') || (top == '[' && c == ']'))
                    {
                        i++;
                        stack.Pop();
                        AfterValue();
                        break;
                    }
                    return $"expected ',' or the end of the {(top == '{' ? "object" : "array")} at {i}";
            }
        }
        return done ? null : "incomplete JSON";

        void AfterValue()
        {
            if (stack.Count == 0) { done = true; }
            else { expect = Expect.CommaOrEnd; }
        }
    }

    private static bool Scalar(string s, ref int i)
    {
        var c = s[i];
        if (c == '"') { return String(s, ref i); }
        foreach (var word in new[] { "true", "false", "null" })
        {
            if (string.CompareOrdinal(s, i, word, 0, word.Length) == 0)
            {
                i += word.Length;
                return true;
            }
        }
        return Number(s, ref i);
    }

    private static bool String(string s, ref int i)
    {
        i++;
        while (i < s.Length)
        {
            var c = s[i];
            if (c == '"')
            {
                i++;
                return true;
            }
            if (c < 0x20) { return false; }
            if (c == '\\')
            {
                if (i + 1 >= s.Length) { return false; }
                var e = s[i + 1];
                if (e == 'u')
                {
                    if (i + 6 > s.Length) { return false; }
                    for (var k = i + 2; k < i + 6; k++)
                    {
                        if (!Hex(s[k])) { return false; }
                    }
                    i += 6;
                    continue;
                }
                if ("\"\\/bfnrt".IndexOf(e) < 0) { return false; }
                i += 2;
                continue;
            }
            i++;
        }
        return false;
    }

    private static bool Number(string s, ref int i)
    {
        var start = i;
        if (i < s.Length && s[i] == '-') { i++; }
        if (i >= s.Length || !Digit(s[i])) { return false; }
        if (s[i] == '0') { i++; }
        else { while (i < s.Length && Digit(s[i])) { i++; } }
        if (i < s.Length && s[i] == '.')
        {
            i++;
            if (i >= s.Length || !Digit(s[i])) { return false; }
            while (i < s.Length && Digit(s[i])) { i++; }
        }
        if (i < s.Length && (s[i] == 'e' || s[i] == 'E'))
        {
            i++;
            if (i < s.Length && (s[i] == '+' || s[i] == '-')) { i++; }
            if (i >= s.Length || !Digit(s[i])) { return false; }
            while (i < s.Length && Digit(s[i])) { i++; }
        }
        // A number runs into its delimiter; "01" leaves a digit behind and fails the next token.
        return i > start && (i >= s.Length || !Digit(s[i]));
    }

    private static bool Digit(char c) => c >= '0' && c <= '9';

    private static bool Hex(char c) => Digit(c) || (c >= 'a' && c <= 'f') || (c >= 'A' && c <= 'F');
}
