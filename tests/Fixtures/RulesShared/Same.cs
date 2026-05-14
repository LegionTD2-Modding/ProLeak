namespace server_triggers.Gameplay
{
    public static class Same
    {
        public static int Unchanged(int x) => x + 1;
    }

    public class Outer
    {
        public class Inner
        {
            public int Method() => 3;
        }
    }

    public static class Hosting
    {
        public static void Call() => RulesHost.Aeon.DoThing();
    }
}

namespace server_triggers.Other
{
    public static class Twin
    {
        public static int One() => 1;
    }
}

namespace server_triggers.Gameplay
{
    public static class Twin
    {
        public static int Two() => 2;
    }
}
