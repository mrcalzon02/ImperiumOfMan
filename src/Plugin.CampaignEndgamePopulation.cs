using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using HarmonyLib;
using MGSC;
using UnityEngine;

namespace ImperiumOfMan
{
    public static partial class Plugin
    {
        private const string CampaignEndgameProvisioned = "iom_endgame_population";
        private const int CampaignEndgameMultiplier = 2;
        private const string HeresyPopulationProfileKey = "iom_heresy_population_profile";
        private const string HeresyPopulationProfileVersion = "2";
        private const string HeresyPopulationTargetKey = "iom_heresy_population_target";

        private static HeresyMission HeresyPopulationDefinition(DungeonGenerationPlan plan) =>
            plan != null && plan.GetParameter(CampaignDeckKey, out string id) &&
            HeresyDefinitions.TryGetValue(id, out var mission) ? mission : null;

        private static bool ShouldDoubleCampaignPopulation(DungeonGenerationPlan plan)
        {
            if (!TryGetCampaignRouteLayout(plan, out _, out _)) return false;
            // The Heresy arc now owns its pressure budget and roster targets;
            // never stack the legacy loot/population doubling on top.
            return HeresyPopulationDefinition(plan) == null;
        }

        private static void ApplyCampaignEndgamePopulation(DungeonGenerationPlan plan)
        {
            if (!ShouldDoubleCampaignPopulation(plan) ||
                plan.CustomParameters.ContainsKey(CampaignEndgameProvisioned))
                return;

            plan.MonstersPointsLimit *= CampaignEndgameMultiplier;
            plan.ItemsPointsLimit *= CampaignEndgameMultiplier;
            plan.AlliesPointsMult /= CampaignEndgameMultiplier;
            plan.CustomParameters[CampaignEndgameProvisioned] = "1";
        }

        // Upgrade old offered mission plans lazily at the generation boundary,
        // not by editing the user's save. Already generated floors are untouched.
        private static void PrepareHeresyPopulation(DungeonGenerationPlan plan, HeresyMission mission, Difficulty difficulty)
        {
            if (!plan.GetParameter(HeresyPopulationProfileKey, out string version) || version != HeresyPopulationProfileVersion)
            {
                plan.MonstersPointsLimit = Mathf.RoundToInt(mission.Encounter.HostilePoints * difficulty.Preset.MonsterPoints);
                plan.ItemsPointsLimit = Mathf.RoundToInt(mission.Encounter.ItemPoints * difficulty.Preset.ItemPoints);
                plan.AlliesPointsMult = 0f;
                plan.AlliesTechLevel = -1;
                plan.CustomParameters.Remove(CampaignEndgameProvisioned);
                plan.CustomParameters[HeresyPopulationProfileKey] = HeresyPopulationProfileVersion;
                plan.CustomParameters[HeresyPopulationTargetKey] = mission.Encounter.RosterTarget(difficulty.Preset.MonsterPoints)
                    .ToString(CultureInfo.InvariantCulture);
            }
        }

        private sealed class CampaignEnemyRoll(DungeonGenerationPlan plan, string faction, HeresyMission heresy)
        {
            internal readonly List<string> Tables = plan.MonstersTableIds;
            internal readonly string Faction = faction;
            internal readonly HeresyMission Heresy = heresy;
            internal readonly int Target = plan.GetParameter(HeresyPopulationTargetKey, out string raw) &&
                int.TryParse(raw, NumberStyles.None, CultureInfo.InvariantCulture, out int value) ? value : 0;
            internal bool Pending = true;
        }

        [ThreadStatic] private static CampaignEnemyRoll _campaignEnemyRoll;

        [HarmonyPatch(typeof(DungeonBuilder), "SpawnDroppableContent")]
        private static class CampaignEnemyRollScope
        {
            private static void Prefix(DungeonGenerationPlan plan, string factionEquipmentId, State ____state,
                out CampaignEnemyRoll __state)
            {
                __state = _campaignEnemyRoll;
                _campaignEnemyRoll = null;
                if (plan == null || !TryGetCampaignRouteLayout(plan, out _, out _)) return;
                var heresy = HeresyPopulationDefinition(plan);
                if (heresy != null)
                    PrepareHeresyPopulation(plan, heresy, ____state.Get<Difficulty>());
                else
                    ApplyCampaignEndgamePopulation(plan);
                _campaignEnemyRoll = new CampaignEnemyRoll(plan, factionEquipmentId, heresy);
            }

            private static Exception Finalizer(Exception __exception, CampaignEnemyRoll __state)
            {
                _campaignEnemyRoll = __state;
                return __exception;
            }
        }

        [HarmonyPatch(typeof(UnitGenerationSystem), nameof(UnitGenerationSystem.GenerateUnitsByPoints))]
        private static class DoubleCampaignHostileRoster
        {
            // Run before FormationSecurityPatrol changes the table list and after it
            // adds the guaranteed garrison. Capture only the outer regular hostile roll.
            [HarmonyPriority(Priority.First)]
            private static void Prefix(List<string> locationIds, string factionId, ref float totalPoints,
                UnitGenerationConditions conditions, out CampaignEnemyRoll __state)
            {
                var roll = _campaignEnemyRoll;
                __state = null;
                if (roll?.Pending != true || !ReferenceEquals(locationIds, roll.Tables) ||
                    !string.Equals(roll.Faction, factionId, StringComparison.Ordinal) ||
                    conditions.IsQuestGroup || conditions.IsEventGroup || totalPoints <= 0) return;
                roll.Pending = false;
                __state = roll;
                if (roll.Heresy == null) totalPoints /= CampaignEndgameMultiplier;
            }

            [HarmonyPriority(Priority.Last)]
            private static void Postfix(List<Unit> __result, CampaignEnemyRoll __state)
            {
                if (__state == null || __result == null || __result.Count == 0) return;
                int incoming = __result.Sum(unit => unit.GetMembersCount());
                Unit Reserve(Unit squad) => new Unit
                {
                    LeaderMobClassId = squad.LeaderMobClassId,
                    Points = squad.Points,
                    Members = new List<string>(squad.Members),
                    FactionId = squad.FactionId,
                    TechLevelLimit = squad.TechLevelLimit,
                    Alliance = squad.Alliance,
                    DebugNote = "Campaign reserve squad"
                };
                if (__state.Heresy == null)
                {
                    foreach (var squad in __result.ToArray()) __result.Add(Reserve(squad));
                    Debug.Log($"[Cvar_ImperiumOfMan] Campaign hostile roster {incoming} → {incoming * CampaignEndgameMultiplier} regular enemies");
                    return;
                }

                // Keep every native original group and guaranteed specialist.
                // Top up only with copies of authored regular squads, never bosses,
                // objective units or event groups. Capacity is bounded; if the native
                // budget already exceeds the target, do not add more.
                var encounter = __state.Heresy.Encounter;
                var templates = __result.Where(s => s.GetMembersCount() > 0 && !IsFormationPatrol(s) &&
                    s.LeaderMobClassId != HeresyCampaign.ChaplainRole).ToArray();
                int count = incoming;
                for (int i = 0; i < encounter.MaximumRoster && templates.Length > 0 && count < __state.Target; i++)
                {
                    var squad = templates[i % templates.Length];
                    int members = squad.GetMembersCount();
                    if (!encounter.CanAddReserve(count, members, __state.Target)) continue;
                    __result.Add(Reserve(squad));
                    count += members;
                }
                Debug.Log($"[Cvar_ImperiumOfMan] Heresy quest {__state.Heresy.Number} roster requested={__state.Target}, native={incoming}, assembled={count}; actual placement remains native");
            }
        }
    }
}
