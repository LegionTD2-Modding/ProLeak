namespace server_triggers.Variables
{
    // The tuning the local server reads, under the game's own names, off the 26.10 values.
    public static partial class Globals
    {
        public static float HourglassMultiplierToAttacker2v2 = 2f;
        public static float HourglassMultiplierToNonAttacker2v2 = 0.5f;
        public static float HourglassMultiplierToAttacker3v3 = System.Math.Max(1f, 2f);
        public static float HourglassMultiplierToNonAttacker3v3 = 0.51f;
        public static float HourglassMultiplierToAttacker4v4 = 2.68f;
        public static float HourglassMultiplierToNonAttacker4v4 = 0.44f;
        public static float LeakBountyScaling4v4 = 1.5f;
        public static int SandboxSupplyCap = 120;
        public static bool NoDoubleWorkers = false;
    }
}
