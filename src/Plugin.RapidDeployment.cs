using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using MGSC;

namespace ImperiumOfMan
{
    public static partial class Plugin
    {
        // These reviewed native/custom packages are mechanical even on a branch
        // whose native body class labels differ. Other modded packages qualify
        // when every possible body of their target role is classified Cyborg.
        private static readonly HashSet<string> RapidMachinePackages = new(StringComparer.Ordinal)
        {
            "packaged_industrial_robot", "packaged_recreational_robot", "packaged_security_robot",
            "packaged_drone", "stationary_turret", "energy_turret", "fire_turret",
            ArcSentry, LanceSentry, MuleDrone, SurveyDrone, BorehandDroid, ConciergeDroid
        };

        private static bool IsRapidDeploymentMachine(BasePickupItem item)
        {
            if (item?.Record<PlaceableDeviceRecord>() is not { } record ||
                record.Usage != PlaceableUsage.AllySpawn) return false;
            if (RapidMachinePackages.Contains(item.Id) ||
                EngineerMachines.Any(machine => machine.Recovered == item.Id)) return true;
            if (string.IsNullOrEmpty(record.TargetObjectId)) return false;
            if (!Data.MobClasses.Ids.Contains(record.TargetObjectId)) return false;
            var role = Data.MobClasses.GetRecord(record.TargetObjectId);
            return role?.BodyTypes != null && role.BodyTypes.Any() &&
                role.BodyTypes.All(id => Data.BodyTypes.Ids.Contains(id) &&
                    Data.BodyTypes.GetRecord(id)?.CreatureClass == CreatureClass.Cyborg);
        }

        // Both native hover feedback and final confirmation already use _maxRange.
        // HasClearPlacementLine, exploration, occupancy, cancel behavior,
        // inventory consumption, native AP accounting and placement are untouched.
        [HarmonyPatch(typeof(SelectPlaceableTarget), "Configure")]
        private static class ExtendNativePlacementRange
        {
            private static void Postfix(BasePickupItem item, Creatures ____creatures, ref int ____maxRange)
            {
                if (!_nativeRapidDeploymentReady || ____creatures?.Player is not { } player) return;
                int rank = ClassPerkRank(player.CreatureData, RapidDeployment);
                if (rank > 0)
                    ____maxRange = RapidDeploymentPolicy.Apply(____maxRange, rank, IsRapidDeploymentMachine(item));
            }
        }

        // No extra action, item cost, activation delay or loading timer edits.
        // Award the existing perk's normal 10 XP once per successful player
        // machine placement, including ordinary adjacent deployment.
        [HarmonyPatch(typeof(ItemInteractionSystem), nameof(ItemInteractionSystem.TryPlaceObject))]
        private static class AwardRapidDeploymentExperience
        {
            private static void Postfix(PerkFactory perkFactory, Creature user, BasePickupItem item, bool __result)
            {
                if (!_nativeRapidDeploymentReady || !__result || user is not Player player ||
                    ClassPerkRank(player.CreatureData, RapidDeployment) == 0 || !IsRapidDeploymentMachine(item)) return;
                AwardClassPerk(player, perkFactory, RapidDeployment);
            }
        }
    }
}
