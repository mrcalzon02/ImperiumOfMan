using System;

namespace ImperiumOfMan
{
    internal static class RapidDeploymentPolicy
    {
        internal static int RangeForRank(int rank) => 1 + Math.Max(0, Math.Min(4, rank));

        // Preserve the native IPlacementRange bonus if it is already larger.
        // Do not stack extra tiles onto another perk's existing range.
        internal static int Apply(int nativeRange, int rank, bool eligibleMachine) =>
            rank > 0 && eligibleMachine ? Math.Max(nativeRange, RangeForRank(rank)) : nativeRange;
    }
}
