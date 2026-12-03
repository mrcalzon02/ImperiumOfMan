using System;
using MGSC;
using UnityEngine;

namespace ImperiumOfMan
{
    public static partial class Plugin
    {
        private static class NativeFloorSpawnBinding
        {
            internal static readonly NativeFloorSpawnContract Contract = Resolve();

            private static NativeFloorSpawnContract Resolve()
            {
                var contract = NativeFloorSpawnContract.Resolve(typeof(ItemOnFloorSystem),
                    new[] { typeof(ItemsOnFloor), typeof(MapGrid), typeof(BasePickupItem), typeof(CellPosition) },
                    out var reason);
                if (contract == null)
                    Debug.LogWarning("[Cvar_ImperiumOfMan] Optional floor-spawn features unavailable: " + reason);
                else
                    Debug.Log("[Cvar_ImperiumOfMan] Native floor-spawn ABI resolved: " +
                        contract.Method.GetParameters().Length + " arguments; native optional defaults");
                return contract;
            }
        }

        private static bool NativeFloorSpawnAvailable => NativeFloorSpawnBinding.Contract != null;

        private static void SpawnCompatibleFloorItem(ItemsOnFloor floor, MapGrid grid,
            BasePickupItem item, CellPosition position)
        {
            var contract = NativeFloorSpawnBinding.Contract;
            if (contract == null)
                throw new InvalidOperationException("Native floor-spawn contract unavailable; caller must gate the feature before modifying items.");
            contract.Invoke(floor, grid, item, position);
        }
    }
}
