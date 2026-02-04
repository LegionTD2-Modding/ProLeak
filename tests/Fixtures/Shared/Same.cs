using System;
using System.Collections.Generic;

namespace Fixtures;

// Built into both fixture assemblies, so its members hash the same in each.
public partial class Sample
{
    public int Same()
    {
        var list = new List<int> { a, 3 };
        if (list.Count > 1)
        {
            return Helper.Twice(list[0]) + "same".Length;
        }
        try
        {
            return Box<int>.Map<string>(a, v => v.ToString()).Length;
        }
        catch (InvalidOperationException)
        {
            return -1;
        }
    }
}

public static class Helper
{
    public static int Twice(int v) => v * 2;
}

public class Box<T>
{
    public static U Map<U>(T value, Func<T, U> f) => f(value);
}

public abstract class Shape
{
    public abstract double Area(double scale);
}

// An enum: the runtime's System.Enum brings interfaces of its own, which differ between runtimes.
public enum Kind
{
    One,
    Two,
}

// A type that declares an interface of the core library itself.
public class Ranked : IComparable<int>
{
    public int CompareTo(int other) => 0;
}

public static class Constants
{
    // Constants that Mono and .NET write differently with ToString("R").
    public static double Epsilon() => 2.220446049250313E-16;

    public static float Hundredth() => 0.01f;
}
