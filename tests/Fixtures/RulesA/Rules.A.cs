using System.Collections.Generic;
using System.Linq;

namespace server_triggers.Gameplay
{
    public static class Changing
    {
        public static float Literal() => 0.94f;

        public static int Lambda(List<int> l) => l.Count(x => x > 1);

        public static IEnumerable<int> Iterate()
        {
            yield return 1;
            yield return 2;
        }

        public static int Neighbour(List<int> l) => l.Count(x => x == 5);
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
        public static int Computed = 4;
        public static float Moving = 1f;
        public static bool PillageBossesEnabled = false;
    }
}
