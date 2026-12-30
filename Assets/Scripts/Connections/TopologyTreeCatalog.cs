using System;

namespace Uptime.Connections
{
    public enum TopologyTreeChoice
    {
        FromRunSeed = 0,
        Seed1701 = 1701,
        Seed42 = 42,
        Seed9001 = 9001,
        Seed314159 = 314159,
        Seed2026 = 2026,
        Seed77 = 77
    }

    // Selects one pinned offline export. This hash has no shared random state with traffic or company plans.
    public static class TopologyTreeCatalog
    {
        private static readonly int[] seeds = { 1701, 42, 9001, 314159, 2026, 77 };
        public static System.Collections.Generic.IReadOnlyList<int> Seeds => System.Array.AsReadOnly(seeds);

        public static int Select(int runSeed, TopologyTreeChoice choice)
        {
            if (choice != TopologyTreeChoice.FromRunSeed)
            {
                int forced = (int)choice;
                if (System.Array.IndexOf(seeds, forced) < 0)
                    throw new ArgumentOutOfRangeException(nameof(choice), "Choose one of the six pinned topology trees.");
                return forced;
            }
            // A matching lab seed keeps the most obvious fixed-seed replay, including 1701.
            if (System.Array.IndexOf(seeds, runSeed) >= 0) return runSeed;
            unchecked
            {
                uint value = (uint)runSeed + 0x6A09E667u;
                value ^= value >> 16;
                value *= 0x7FEB352Du;
                value ^= value >> 15;
                value *= 0x846CA68Bu;
                value ^= value >> 16;
                return seeds[(int)(value % (uint)seeds.Length)];
            }
        }

        public static string ResourcePath(int seed)
        {
            if (System.Array.IndexOf(seeds, seed) < 0)
                throw new ArgumentOutOfRangeException(nameof(seed), "Unknown pinned topology tree.");
            return "TopologyTrees/uptime-" + seed + "-v1.1-tree";
        }
    }
}
