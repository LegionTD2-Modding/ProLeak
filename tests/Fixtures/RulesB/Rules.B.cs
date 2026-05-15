using System.Collections.Generic;
using System.Linq;

namespace server_triggers.Gameplay
{
    public static class Changing
    {
        public static float Literal() => 0.95f;

        public static int Lambda(List<int> l) => l.Count(x => x > 2);

        public static IEnumerable<int> Iterate()
        {
            yield return 1;
            yield return 2;
        }

        public static int Added(List<int> l) => l.Sum(x => x * 2);

        public static int Neighbour(List<int> l) => l.Count(x => x == 5);
    }

    public static class MoreHosting
    {
        public static void Call() => RulesHost.Aeon.NewThing();
    }
}

namespace server_triggers.Variables
{
    public static partial class Globals
    {
        public static float F = 0.5f;
        public static int I = 7;
        public static bool T = true;
        public static bool Fa = false;
        public static string S = "seven";
        public const int C = 9;
        public static int[] E = new int[3];
        public static int Computed = System.Math.Max(2, 3);
        public static float Moving = 2f;
        public static bool PillageBossesEnabled = true;
    }
}
