using System;
using System.Collections.Generic;
using System.Reflection.Emit;
using System.Linq;
using System.Runtime.CompilerServices;
using HarmonyLib;
using MGSC;
using UnityEngine;

namespace ImperiumOfMan
{
    public static partial class Plugin
    {
        // Normal campaigns are registered by default. Only the disposable runner may
        // substitute its separate prerequisite; no disk marker is read.
        private const string HeresyFixtureEnvironment = "IOM_HERESY_FIXTURE";
        private const string MagnumAlliance = "iom_magnum_alliance";
        private const string HeresyNoBramfatura = "No_Bramfatura";
        private static bool _heresyRegistered;
        private static bool _heresyFixtureOnly;
        private static bool _heresyDeckCountReady;
        private static bool _heresyFixturePlanAuditDone;

        private sealed class HeresyOfferRetry
        {
            internal string QuestId;
            internal float NextAttempt;
        }

        private static readonly ConditionalWeakTable<StoryTriggers, HeresyOfferRetry> HeresyOfferRetries = new();
        private static readonly ConditionalWeakTable<Factions, StoryTriggers> HeresyTradeContext = new();
        private static readonly ConditionalWeakTable<Factions, Faction> DetachedMagnum = new();
        private static readonly Dictionary<string, HeresyMission> HeresyDefinitions =
            HeresyCampaign.Missions.ToDictionary(m => m.Id, StringComparer.Ordinal);

        private static HeresyMission HeresyDefinition(Mission mission) =>
            _heresyRegistered && mission?.IsStoryMission == true &&
            HeresyDefinitions.TryGetValue(mission.StoryId, out var definition) ? definition : null;

        private static string HeresyEvidenceItem(HeresyMission m) => m.Id + "_evidence";
        private static string HeresyRoster(int tier) => "iom_heresy_hostile_tier_" + tier;
        private static string DepositionSecured => HeresyCampaign.ChaplainRole + "_deposition_secured";

        private static void RegisterHeresyCampaign()
        {
            // The headed runner supplies this only to its owned process. Normal play
            // always requires actual completion of the original Imperial campaign.
            _heresyFixtureOnly = Environment.GetEnvironmentVariable(HeresyFixtureEnvironment) == "fixture-slot-2";
            if (!_heresyDeckCountReady)
            {
                Debug.LogWarning("[Cvar_ImperiumOfMan] Heresy campaign unavailable: native stage-count anchor not resolved");
                return;
            }
            // The native factory uses the beneficiary's type for mission names; the native UI
            // and completion code also resolve its ID. Supply a detached object on explicit lookup.
            // Do not append Magnum to the live faction collection or its AI questline.
            var lookup = AccessTools.Method(typeof(Factions), "Get", new[] { typeof(string), typeof(bool) });
            if (lookup == null || lookup.ReturnType != typeof(Faction))
            {
                Debug.LogWarning("[Cvar_ImperiumOfMan] Heresy campaign unavailable: Factions.Get(string,bool) not resolved");
                return;
            }
            var emblem = ReadItemSprite("magnum_faction_icon", null);
            if (emblem == null)
            {
                Debug.LogWarning("[Cvar_ImperiumOfMan] Heresy campaign unavailable: Magnum emblem missing");
                return;
            }
            var descriptor = ScriptableObject.CreateInstance<FactionDescriptor>();
            descriptor.name = "MagnumCampaignFaction";
            descriptor._bigIcon = descriptor._smallIcon = emblem;
            descriptor._bigVersusBeneficiary = descriptor._bigVersusVictim = emblem;
            descriptor._smallVersusBeneficiary = descriptor._smallVersusVictim = emblem;
            var alliance = ScriptableObject.CreateInstance<AllianceDescriptor>();
            alliance.name = "MagnumCampaignAlliance";
            alliance._normalIcon = alliance._hoverIcon = emblem;
            var portrait = ScriptableObject.CreateInstance<PortraitDescriptor>();
            portrait.name = "Magnum company transmission";
            portrait._normalSprite = emblem;
            StageRecord(Data.Alliances, MagnumAlliance, new AllianceRecord
            {
                Id = MagnumAlliance, ContentDescriptor = alliance, DefaultFactionType = FactionType.Corp,
                AllowStrife = false, TradeFactionLists = []
            });
            StageDescriptor("alliances", MagnumAlliance, alliance);
            StageRecord(Data.Factions, HeresyCampaign.PlayerIdentity, new FactionRecord
            {
                Id = HeresyCampaign.PlayerIdentity, ContentDescriptor = descriptor,
                Enabled = false, InitialPower = 0, InitialTechLevel = 1,
                FactionType = FactionType.Corp, AllianceType = MagnumAlliance,
                SpawnMissionChance = 0, InitialPlayerReputation = 0, GuardCreatureId = PdfRole,
                CEOGuardCreatureId = CadianRole, AgentCreatureId = "manager",
                UseGeneralRewards = false, CanBeTraded = false, CanBeCaptured = false, ItemDropCategories = []
            });
            StageDescriptor("factions", HeresyCampaign.PlayerIdentity, descriptor);
            string portraitId = "faction_" + HeresyCampaign.PlayerIdentity;
            StageRecord(Data.Portraits, portraitId, new ConfigTableRecord { Id = portraitId, ContentDescriptor = portrait });
            StageDescriptor("portraits", portraitId, portrait);

            RegisterImperialRole(HeresyCampaign.ChaplainRole, "security", "Chaplain of Titan",
                GoldenSword, GoldenHelm, GoldenCuirass, GoldenGreaves, GoldenSabatons, GoldenWard);

            foreach (var definition in HeresyCampaign.Missions)
            {
                var m = definition;
                int tier = m.MaximumTier;
                if (m.Objective is HeresyObjective.Recover or HeresyObjective.Hunt)
                {
                    var evidence = CloneItem<TrashRecord>(HeresyEvidenceItem(m), "quest_fresco_data", tier, 0, null);
                    evidence.Categories = [];
                    evidence.MaxStack = 1;
                    RegisterItem("trash", evidence, m.Evidence, "Sealed evidence for the Magnum's appeal.");
                }
                var (condition, parameters) = m.Objective switch
                {
                    HeresyObjective.Recover => (WinCondition.ItemInInventoryById, new List<string> { HeresyEvidenceItem(m), "1" }),
                    HeresyObjective.Sabotage => (WinCondition.KillObstacle, new List<string> { m.Target, "1" }),
                    HeresyObjective.Escort => (WinCondition.EscortVIP, new List<string> { m.Target }),
                    HeresyObjective.Hunt => (WinCondition.KillMonster, new List<string> { m.Target, "1" }),
                    _ => throw new InvalidOperationException("Unknown heresy objective " + m.Objective)
                };
                StageRecord(Data.StoryMissions, m.Id, new StoryMissionRecord
                {
                    Id = m.Id, StationId = m.Station, BeneficiaryFactionId = HeresyCampaign.PlayerIdentity,
                    VictimFactionId = ItemCategory, QuestlineOwnerId = HeresyCampaign.PlayerIdentity,
                    PrizeItems = [], WinCondition = condition, WinConditionParameters = parameters,
                    AddTriggersOnCompletion = [], MinTechLevel = tier, ShownDifficulty = m.Encounter.ShownDifficulty,
                    FactionIdsByStages = [], ItemsPointsByStages = [], MonsterPointsByStages = [],
                    ItemsRequirement = [], ItemsRequirementAny = []
                });
                Registrations.Add(() =>
                {
                    string title = m.Title + " — Magnum vs Imperium";
                    string briefing = m.IssuerLabel + "\n\n" + m.Briefing;
                    TranslationPatch.AddCampaignQuest(m.Id, title, briefing, m.Task,
                        m.Report, "The Writ of Heresy (" + (m.Number - 20) + "/10) · " + m.Matchup);
                    TranslationPatch.AddCampaignDeckNames(m.Id, m.EntryDeck, m.MiddleDeck, m.FinalDeck);
                });
            }
            Registrations.Add(() =>
            {
                TranslationPatch.AddMagnumCampaignIdentity(HeresyCampaign.PlayerIdentity, MagnumAlliance);
                RegisterHeresyRosters();
                // Patch the exact resolved lookup only after all dependent records are registered.
                new Harmony(HarmonyId).Patch(lookup, prefix: new HarmonyMethod(
                    AccessTools.Method(typeof(Plugin), nameof(ResolveDetachedMagnum))));
                _heresyRegistered = true;
                Debug.Log("[Cvar_ImperiumOfMan] Heresy campaign registered: ten native story records; normal activation requires Inner Writ completion");
            });
        }

        private static bool ResolveDetachedMagnum(object __instance, string __0, ref Faction __result)
        {
            if (!_heresyRegistered || __0 != HeresyCampaign.PlayerIdentity || __instance is not Factions factions)
                return true;
            __result = DetachedMagnum.GetValue(factions, _ => Faction.Create(HeresyCampaign.PlayerIdentity));
            return false;
        }

        private static void RegisterHeresyRosters()
        {
            // Use dedicated tables so current station ownership and faction technology cannot
            // silently replace an authored garrison with a corporation or a higher-tier army.
            var specialists = new (int Tier, string Leader, string Member)[]
            {
                (3, SubductorRole, VigilantRole), (3, IceMarksmanRole, IceRiflemanRole),
                (3, LegionSupportRole, LegionRiflemanRole), (4, DropSpotterRole, DropRiflemanRole),
                (5, CombatEngineerRole, SiegeRiflemanRole), (6, ScionSpecialistRole, ScionRiflemanRole),
                (7, VanguardRole, RangerRole), (8, FlamerSisterRole, BattleSisterRole),
                (9, InterrogatorRole, PistoleerRole), (10, PaladinRole, ArmsmanRole),
                (10, PaladinGunnerRole, ArmsmanRole), (11, GoldenPaladinRole, ArmsmanRole)
            };
            for (int tier = 1; tier <= GoldenTier; tier++)
            {
                string table = HeresyRoster(tier);
                Data.LocationUnitDrop.AddRecord(table, CreateUnitDrop(tier, 2, 3, 54, null, PdfRole));
                if (tier >= 2)
                    Data.LocationUnitDrop.AddRecord(table, CreateUnitDrop(tier, 1, 2, 95, CadianRole, PdfRole));
                foreach (var formation in specialists.Where(f => f.Tier == tier))
                {
                    var squad = CreateUnitDrop(tier, 1, 1, FormationPatrolPoints, formation.Leader, formation.Member);
                    squad.Weight = 30;
                    Data.LocationUnitDrop.AddRecord(table, squad);
                }
            }
        }

        [Hook(ModHookType.AfterSpaceLoaded)]
        public static void KeepMagnumOutsideFactionSimulation(IModContext context)
        {
            if (!_heresyRegistered) return;
            var factions = context.State.Get<Factions>();
            HeresyTradeContext.Remove(factions);
            if (!_heresyFixtureOnly || context.State.Get<SavedGameMetadata>().Slot == 2)
                HeresyTradeContext.Add(factions, context.State.Get<StoryTriggers>());
            // Disabled records should not create active factions. Defensively remove any
            // materialized instance on load; the detached lookup remains available.
            if (factions.Values.RemoveAll(f => f.Id == HeresyCampaign.PlayerIdentity) > 0)
            {
                CacheSystem.CacheFactionRelations(context.State.Get<FactionCachedData>(), factions);
                Debug.LogWarning("[Cvar_ImperiumOfMan] Removed simulated Magnum instance; using detached presentation identity");
            }
        }

        private static Func<string, bool> HeresyPassed(StoryTriggers triggers) =>
            HeresyCampaign.EligibleTriggers(triggers.IsPassed, _heresyFixtureOnly);

        private static bool HasHeresyDeclaration(StoryTriggers triggers) =>
            _heresyRegistered && HeresyCampaign.BlocksOrdinaryImperialContracts(HeresyPassed(triggers));

        // Preserve native procedural generation (lifts, arrival, objectives, presets).
        // Replace only its calculated combat-deck count for our ten registered quests.
        private static int OverrideHeresyDeckCount(int nativeCount, Mission mission) =>
            HeresyDefinition(mission)?.CombatDeckCount ?? nativeCount;

        [HarmonyPatch(typeof(MissionFactory), "GenerateProceduralStructure",
            new Type[] { typeof(Mission), typeof(ProcMissionTemplate), typeof(Faction), typeof(string), typeof(string) })]
        private static class AuthoredHeresyDeckCount
        {
            private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
            {
                var codes = instructions.ToList();
                var max = AccessTools.Method(typeof(Mathf), nameof(Mathf.Max), new[] { typeof(int), typeof(int) });
                var range = AccessTools.Method(typeof(UnityEngine.Random), nameof(UnityEngine.Random.Range),
                    new[] { typeof(int), typeof(int) });
                var round = AccessTools.Method(typeof(Mathf), nameof(Mathf.RoundToInt), new[] { typeof(float) });
                var replace = AccessTools.Method(typeof(Plugin), nameof(OverrideHeresyDeckCount));
                var anchors = new List<int>();
                if (max != null && range != null && round != null && replace != null)
                {
                    for (int i = 0; i < codes.Count; i++)
                    {
                        if (!codes[i].Calls(max)) continue;
                        var preceding = codes.Skip(Math.Max(0, i - 24)).Take(Math.Min(24, i)).ToArray();
                        if (preceding.Any(c => c.Calls(range)) && preceding.Any(c => c.Calls(round)))
                            anchors.Add(i);
                    }
                }
                _heresyDeckCountReady = anchors.Count == 1;
                if (!_heresyDeckCountReady)
                {
                    Debug.LogWarning("[Cvar_ImperiumOfMan] Heresy stage-count patch skipped: expected one native stage-count anchor, found " + anchors.Count);
                    return codes; // Preserve every native and existing campaign mission.
                }
                codes.InsertRange(anchors[0] + 1, new[]
                {
                    new CodeInstruction(OpCodes.Ldarg_1),
                    new CodeInstruction(OpCodes.Call, replace)
                });
                return codes;
            }
        }

        [Hook(ModHookType.SpaceUpdateAfterGameLoop)]
        public static void OfferHeresyCampaign(IModContext context)
        {
            if (!_heresyRegistered) return;
            var state = context.State;
            if (_heresyFixtureOnly && state.Get<SavedGameMetadata>().Slot != 2) return;
            var triggers = state.Get<StoryTriggers>();
            var travel = state.Get<TravelMetadata>();
            if (travel.IsInBramfatura || travel.IsInTravel) return;
            var factions = state.Get<Factions>();
            var imperium = factions.Get(ItemCategory, logMissing: false);
            if (imperium == null || !factions.IsEnabledFaction(imperium)) return;
            HeresyTradeContext.GetValue(factions, _ => triggers);
            if (_heresyFixtureOnly && !triggers.IsPassed(HeresyCampaign.FixturePrerequisite))
                triggers.Pass(HeresyCampaign.FixturePrerequisite);
            var passed = HeresyPassed(triggers);
            bool declaring = HeresyCampaign.CanDeclare(passed);
            if (HeresyCampaign.CanCountermand(passed))
                triggers.Pass(HeresyCampaign.Countermand);
            // Do not suspend the player's Imperial access until quest 21 has an actual
            // destination and a valid generated mission. Existing declarations still resume.
            var definition = declaring ? HeresyCampaign.Missions[0] : HeresyCampaign.Next(passed);
            if (definition == null) return;
            var missions = state.Get<Missions>();
            if (_heresyFixtureOnly && !_heresyFixturePlanAuditDone)
                AuditHeresyFixturePlans(state);
            // Keep the current mission (including a failed/evacuated attempt) available.
            if (missions.Values.Any(m => m.IsStoryMission && m.StoryId == definition.Id))
            {
                if (declaring) triggers.Pass(HeresyCampaign.Declaration);
                return;
            }
            var retry = HeresyOfferRetries.GetValue(triggers, _ => new HeresyOfferRetry());
            float now = Time.realtimeSinceStartup;
            if (retry.QuestId == definition.Id && now < retry.NextAttempt) return;
            // Invalid or temporarily unavailable native plans must not throw or allocate
            // an entire endgame mission on every rendered space update.
            retry.QuestId = definition.Id;
            retry.NextAttempt = now + 5f;
            var stations = state.Get<Stations>();
            var station = ResolveHeresyStation(stations, missions, definition);
            if (station == null) return;
            Mission mission;
            try { mission = BuildHeresyRaid(state, station, definition); }
            catch (Exception error)
            {
                Debug.LogWarning("[Cvar_ImperiumOfMan] Heresy offer deferred | " + definition.Id +
                    " | " + error.GetType().Name + ": " + error.Message);
                return;
            }
            if (mission == null) return;
            if (missions.Values.Any(m => m.StationId == station.Id))
                MissionSystem.RemoveMission(missions, station.Id);
            missions.Values.Add(mission);
            if (declaring) triggers.Pass(HeresyCampaign.Declaration);
            if (travel.CurrentSpaceObject == station.SpaceObjectId && UI.IsShowing<SpaceHudScreen>())
                UI.Get<SpaceHudScreen>().RefreshUIOnArrival(travel.CurrentSpaceObject);
            HeresyOfferRetries.Remove(triggers);
            Debug.Log("[Cvar_ImperiumOfMan] Heresy mission offered | " + definition.Id + " | " + station.Id);
        }

        private static Station ResolveHeresyStation(Stations stations, Missions missions, HeresyMission definition)
        {
            var station = stations.Get(definition.Station, logMissing: false);
            if (station != null)
                return missions.Values.Any(m => m.IsStoryMission && m.StationId == station.Id) ? null : station;

            // A deleted location is never resurrected or conquered by this campaign.
            // Preserve the original body and avoid overwriting an unrelated story mission.
            var original = Data.Stations.GetRecord(definition.Station);
            if (original == null) return null;
            return stations.Values.Where(s => s.SpaceObjectId == original.SpaceObjectId &&
                    !missions.Values.Any(m => m.IsStoryMission && m.StationId == s.Id))
                .OrderByDescending(s => s.OwnerFactionId == ItemCategory)
                .ThenBy(s => s.Id, StringComparer.Ordinal).FirstOrDefault();
        }

        // Only the authorized process-scoped, slot-2 fixture can request this audit.
        // Build native plans on fresh local Mission objects; do not add these objects to
        // Missions, pass evidence flags, move the ship, award items or generate live floors.
        // Restore Unity's random state so diagnostic planning does not change the real offer.
        private static void AuditHeresyFixturePlans(State state)
        {
            if (!_heresyFixtureOnly || state.Get<SavedGameMetadata>().Slot != 2 || _heresyFixturePlanAuditDone)
                return;
            _heresyFixturePlanAuditDone = true;
            var randomState = UnityEngine.Random.state;
            int passed = 0;
            try
            {
                var stations = state.Get<Stations>();
                var missions = state.Get<Missions>();
                foreach (var definition in HeresyCampaign.Missions)
                {
                    try
                    {
                        // An existing story at this station does not prevent auditing its
                        // template; the diagnostic never replaces that mission.
                        var station = stations.Get(definition.Station, logMissing: false) ??
                            ResolveHeresyStation(stations, missions, definition);
                        var candidate = station == null ? null : BuildHeresyRaid(state, station, definition);
                        if (candidate == null)
                        {
                            Debug.LogWarning("[Cvar_ImperiumOfMan] IOM_HERESY_PLAN_FAIL quest=" +
                                definition.Number + " reason=unavailable_or_invalid_plan");
                            continue;
                        }
                        passed++;
                        Debug.Log("[Cvar_ImperiumOfMan] IOM_HERESY_PLAN_PASS quest=" + definition.Number +
                            " decks=" + definition.CombatDeckCount + " objective=" + definition.Objective +
                            " station=" + station.Id + " difficulty=" + candidate.MissionDifficulty);
                    }
                    catch (Exception error)
                    {
                        Debug.LogWarning("[Cvar_ImperiumOfMan] IOM_HERESY_PLAN_FAIL quest=" +
                            definition.Number + " reason=" + error.GetType().Name + ": " + error.Message);
                    }
                }
            }
            finally
            {
                UnityEngine.Random.state = randomState;
                Debug.Log("[Cvar_ImperiumOfMan] IOM_HERESY_PLAN_SUMMARY passed=" + passed +
                    " total=" + HeresyCampaign.Missions.Count + " geometry_and_combat=not_run");
            }
        }

        private static bool ValidateHeresyPlan(Mission mission, HeresyMission definition)
        {
            string finalId = "stage" + definition.CombatDeckCount;
            if (mission.WorldStructure.FindLastStage()?.ID != finalId ||
                !mission.LocationPlans.TryGetValue(finalId, out var final)) return false;
            foreach (int index in Enumerable.Range(1, definition.CombatDeckCount))
            {
                string stageId = "stage" + index;
                if (!mission.LocationPlans.TryGetValue(stageId, out var plan) ||
                    !plan.MonstersTableIds.Contains(HeresyRoster(definition.EnemyTier(stageId))) ||
                    plan.AlliesPointsMult != 0f || plan.AlliesTechLevel != -1 ||
                    !plan.GetParameter(CampaignDeckKey, out string deck) || deck != definition.Id)
                    return false;
                var lifts = plan.GetRule(PresetRuleType.Lifts);
                if (lifts == null || lifts.PresetBinaryIds.Count == 0) return false;
            }

            // Validate the generated objective payload, not merely the authored story record.
            string evidence = HeresyEvidenceItem(definition);
            if (definition.Objective == HeresyObjective.Recover || definition.Objective == HeresyObjective.Hunt)
            {
                if (final.AdditionalItemIdsDrop.Count(id => id == evidence) != 1 ||
                    mission.LocationPlans.Where(p => p.Key != finalId)
                        .Any(p => p.Value.AdditionalItemIdsDrop.Contains(evidence))) return false;
                if (definition.Objective == HeresyObjective.Hunt &&
                    (final.AdditionalMonsterIdsDrop.Count(id => id == definition.Target) != 1 ||
                     mission.LocationPlans.Where(p => p.Key != finalId)
                         .Any(p => p.Value.AdditionalMonsterIdsDrop.Contains(definition.Target)))) return false;
                return true;
            }

            return final.Rules.Any(rule => rule.RuleType == PresetRuleType.ObjectiveRooms &&
                rule.Count > 0 && rule.PresetBinaryIds.Count > 0);
        }

        private static Mission BuildHeresyRaid(State state, Station station, HeresyMission m)
        {
            var record = Data.StoryMissions.GetRecord(m.Id);
            var templateStation = m.TemplateStation == null ? station.Record : Data.Stations.GetRecord(m.TemplateStation);
            var template = templateStation == null ? null : Data.ProcMissionTemplates.GetRecord(templateStation.MissionTemplateId);
            var sponsor = state.Get<Factions>().Get(HeresyCampaign.PlayerIdentity, logMissing: false);
            if (record == null || template == null || sponsor == null) return null;
            int tier = m.MaximumTier;
            var now = state.Get<SpaceTime>().Time;
            var mission = new Mission
            {
                IsStoryMission = true, StoryId = m.Id, StationId = station.Id,
                BeneficiaryFactionId = HeresyCampaign.PlayerIdentity, VictimFactionId = ItemCategory,
                CreationTime = now, ExpireTime = now.AddYears(100),
                // MinTechLevel is the native enemy-equipment field, never a player unlock gate.
                // Actual enemy tier is pinned below; all raids are endgame difficulty.
                BramfaturaId = HeresyNoBramfatura, StagesNameId = m.Id, MinTechLevel = tier,
                MissionDifficulty = m.Encounter.MissionDifficulty,
                WorldStructure = new GameWorldStructure(), BeneficiaryReputationDelta = 0, VictimReputationDelta = 0,
                ProcMissionType = m.Objective switch
                {
                    HeresyObjective.Recover => ProceduralMissionType.Espionage,
                    HeresyObjective.Sabotage => ProceduralMissionType.Sabotage,
                    HeresyObjective.Escort => ProceduralMissionType.Escort,
                    _ => ProceduralMissionType.Elimination
                }
            };
            mission.WinCondition.Init(record);
            var factory = state.Get<MissionFactory>();
            factory.GenerateProceduralStructure(mission, template, sponsor, ItemCategory, HeresyRoster(tier));
            var decks = mission.LocationPlans.Keys.Where(id => id.StartsWith("stage", StringComparison.Ordinal)).ToArray();
            if (decks.Length != m.CombatDeckCount ||
                !Enumerable.Range(1, m.CombatDeckCount).All(i => mission.LocationPlans.ContainsKey("stage" + i)))
            {
                Debug.LogError("[Cvar_ImperiumOfMan] Heresy quest " + m.Number + " generated unexpected combat-deck count: " + decks.Length);
                return null;
            }
            var preset = state.Get<Difficulty>().Preset;
            int stageIndex = 0;
            foreach (var entry in mission.LocationPlans.OrderBy(e => e.Key, StringComparer.Ordinal))
            {
                var plan = entry.Value;
                plan.AlliesPointsMult = 0f;
                plan.AlliesTechLevel = -1;
                if (!entry.Key.StartsWith("stage", StringComparison.Ordinal)) continue;
                int deckTier = m.EnemyTier(entry.Key);
                if (deckTier != tier)
                {
                    plan.MonstersTableIds.RemoveAll(t => t == HeresyRoster(tier));
                    plan.MonstersTableIds.Add(HeresyRoster(deckTier));
                }
                // Encounter points are independent of the roster's equipment tier.
                plan.ItemsPointsLimit = Mathf.RoundToInt(m.Encounter.ItemPoints * preset.ItemPoints);
                plan.MonstersPointsLimit = Mathf.RoundToInt(m.Encounter.HostilePoints * preset.MonsterPoints);
                plan.CustomParameters[HeresyPopulationProfileKey] = HeresyPopulationProfileVersion;
                plan.CustomParameters[HeresyPopulationTargetKey] = m.Encounter.RosterTarget(preset.MonsterPoints)
                    .ToString(System.Globalization.CultureInfo.InvariantCulture);
                // Existing formation patch guarantees a specialist formation at this deck's tier.
                var garrisons = FormationPatrols.Where(f => f.Tier == deckTier).ToArray();
                if (garrisons.Length > 0) plan.MonstersTableIds.Add(garrisons[stageIndex++ % garrisons.Length].GarrisonTable);
                Debug.Log($"[Cvar_ImperiumOfMan] Heresy encounter {m.Number}/{entry.Key}: enemy tier={deckTier}; difficulty={m.Encounter.MissionDifficulty}; hostile points={plan.MonstersPointsLimit}; requested roster={m.Encounter.RosterTarget(preset.MonsterPoints)}");
            }
            if (m.Objective == HeresyObjective.Hunt)
            {
                var final = mission.WorldStructure.FindLastStage();
                if (final == null || !mission.LocationPlans.TryGetValue(final.ID, out var plan)) return null;
                plan.AdditionalItemIdsDrop.Add(HeresyEvidenceItem(m));
            }
            ApplyCampaignDecks(mission);
            if (!ValidateHeresyPlan(mission, m))
            {
                Debug.LogWarning("[Cvar_ImperiumOfMan] Heresy quest " + m.Number +
                    " rejected: final objective, hostile roster or native lift plan is incomplete");
                return null;
            }
            Debug.Log("[Cvar_ImperiumOfMan] Heresy quest " + m.Number + " built with " + decks.Length + " combat decks");
            return mission;
        }

        // Both native equipment-lookup overloads otherwise clamp to the live Imperial
        // technology, which would make an early mission spawn endgame troops.
        [HarmonyPatch]
        private static class PinHeresyEnemyTech
        {
            private static IEnumerable<System.Reflection.MethodBase> TargetMethods() =>
                typeof(MissionSystem).GetMethods().Where(m => m.Name == nameof(MissionSystem.GetFactionEquipmentId) &&
                    m.GetParameters().Length == 5);
            private static void Postfix(Mission mission, object __1, ref string factionEquipmentId, ref int baseTechLevel)
            {
                var definition = HeresyDefinition(mission);
                if (definition == null) return;
                factionEquipmentId = ItemCategory;
                string stage = __1 is LocationMetadata location ? location.LocationId : __1 as string;
                baseTechLevel = definition.EnemyTier(stage);
            }
        }

        [HarmonyPatch(typeof(SpaceGameMode), "StartMission")]
        private static class RequireHeresyEligibility
        {
            private static bool Prefix(Mission mission, State ____state, ref bool ____finished)
            {
                if (!_heresyRegistered || mission == null) return true;
                if (_heresyFixtureOnly && ____state.Get<SavedGameMetadata>().Slot != 2) return true;
                var triggers = ____state.Get<StoryTriggers>();
                var definition = HeresyDefinition(mission);
                bool blocked = definition != null
                    ? !HeresyCampaign.CanLaunch(definition.Id, HeresyPassed(triggers))
                    : !mission.IsStoryMission && mission.BeneficiaryFactionId == ItemCategory && HasHeresyDeclaration(triggers);
                if (!blocked) return true;
                ____finished = false;
                UI.BackToDefault();
                UI.Chain<AlertDialogWindow>().Invoke(w => w.Configure(
                    "Imperial commissions are suspended until the declaration of heresy is countermanded.")).Show();
                return false;
            }
        }

        // Restrict Imperial-owned station visits while the writ is active without
        // touching faction reputation, the economic simulation, or mission destinations.
        [HarmonyPatch(typeof(StationSystem), nameof(StationSystem.GetStationStatus))]
        private static class HeresyImperialStationStatus
        {
            private static void Postfix(Factions factions, Station station, ref StationStatus __result)
            {
                if (!_heresyRegistered || station?.OwnerFactionId != ItemCategory ||
                    __result != StationStatus.Peaceful) return;
                if (HeresyTradeContext.TryGetValue(factions, out var triggers) && HasHeresyDeclaration(triggers))
                    __result = StationStatus.NoReputationToVisit;
            }
        }

        [HarmonyPatch(typeof(SpaceGameMode), "VisitStation")]
        private static class RequireHeresyStationAccess
        {
            private static bool Prefix(Station station, State ____state, ref bool ____finished)
            {
                if (!_heresyRegistered || station?.OwnerFactionId != ItemCategory ||
                    (_heresyFixtureOnly && ____state.Get<SavedGameMetadata>().Slot != 2) ||
                    !HasHeresyDeclaration(____state.Get<StoryTriggers>())) return true;
                ____finished = false;
                UI.BackToDefault();
                UI.Chain<AlertDialogWindow>().Invoke(w => w.Configure(
                    "Imperial station access is suspended until the declaration of heresy is countermanded.")).Show();
                return false;
            }
        }

        [Hook(ModHookType.DungeonUpdateAfterGameLoop)]
        public static void TransmitChaplainDeposition(IModContext context)
        {
            if (!_heresyRegistered) return;
            var state = context.State;
            var raid = state.Get<RaidMetadata>();
            if (raid.RaidType != RaidType.StoryMission || raid.CustomCounters.ContainsKey(DepositionSecured)) return;
            var definition = HeresyDefinition(state.Get<Missions>().Get(raid));
            if (definition?.Objective != HeresyObjective.Hunt) return;
            var player = state.Get<Creatures>().Player;
            if (player == null || player.CreatureData.Health.Dead) return;
            string item = HeresyEvidenceItem(definition);
            if (player.CreatureData.Inventory.GetSpecificItemCount(item) < 1) return;
            player.CreatureData.Inventory.RemoveSpecificItem(item, 1);
            raid.CustomCounters[DepositionSecured] = 1;
            Debug.Log("[Cvar_ImperiumOfMan] Chaplain deposition secured for this raid");
        }

        [HarmonyPatch(typeof(MissionSystem), nameof(MissionSystem.ProcessFinishedDungeonData))]
        private static class ValidateHeresyExtraction
        {
            private static void Prefix(Missions missions, RaidMetadata raidMetadata, DungeonFinishedData finishedData,
                StoryTriggers storyTriggers, Mercenaries mercenaries)
            {
                if (!_heresyRegistered || finishedData.Reason != GameFinishedReason.MissionFinished) return;
                var definition = HeresyDefinition(missions.Get(raidMetadata));
                if (definition == null) return;
                bool objective = raidMetadata.WinCondition.WinConditionsPassed;
                bool evidence = definition.Objective != HeresyObjective.Hunt ||
                    raidMetadata.CustomCounters.ContainsKey(DepositionSecured);
                // The native MissionFinished reason also covers VictoryDeath.
                // Heresy requires the living mercenary and evidence to extract.
                bool extractedAlive = (mercenaries.MercenaryInRaid != null && !mercenaries.MercenaryInRaid.CreatureData.Health.Dead) &&
                    finishedData.DeathReason != HealthInfo.DeathReason.VictoryDeath;
                if (!HeresyCampaign.CanRecordEvidence(definition.Id, objective, evidence, extractedAlive, HeresyPassed(storyTriggers)))
                {
                    raidMetadata.WinCondition.SetWinConditionPassed(false);
                    Debug.Log("[Cvar_ImperiumOfMan] Heresy extraction not verified | " + definition.Id +
                        " | alive=" + extractedAlive + " objective=" + objective + " evidence=" + evidence);
                }
            }
        }

        // Native MissionFinishedByPlayer clamps reputation and can wipe trade relations.
        // Native raid processing still runs (cargo, clones, save, UI, finished-story marker).
        // Only the heresy-specific faction/economic side effects are replaced.
        [HarmonyPatch(typeof(MissionSystem), nameof(MissionSystem.MissionFinishedByPlayer))]
        private static class AvoidHeresyFactionSideEffects
        {
            private static bool Prefix(Missions missions, Mission mission)
            {
                if (HeresyDefinition(mission) == null) return true;
                missions.Values.Remove(mission);
                return false;
            }
        }

        [HarmonyPatch(typeof(StorySystem), nameof(StorySystem.MissionFinished))]
        private static class AdvanceHeresyAfterExtraction
        {
            private static bool Prefix(StoryTriggers storyTriggers, RaidMetadata raidMetadata, Mission mission,
                Mercenaries mercenaries, bool success)
            {
                var definition = HeresyDefinition(mission);
                if (definition == null) return true;
                bool evidence = definition.Objective != HeresyObjective.Hunt ||
                    raidMetadata.CustomCounters.ContainsKey(DepositionSecured);
                bool extractedAlive = (mercenaries.MercenaryInRaid != null && !mercenaries.MercenaryInRaid.CreatureData.Health.Dead);
                if (success && HeresyCampaign.CanRecordEvidence(definition.Id,
                    raidMetadata.WinCondition.WinConditionsPassed, evidence, extractedAlive, HeresyPassed(storyTriggers)))
                {
                    storyTriggers.Pass(definition.EvidenceTrigger);
                    if (HeresyCampaign.CanCountermand(HeresyPassed(storyTriggers)))
                        storyTriggers.Pass(HeresyCampaign.Countermand);
                    Debug.Log("[Cvar_ImperiumOfMan] Heresy evidence verified | " + definition.Id);
                }
                // No native questline owner advancement, relation changes, or claims.
                return false;
            }
        }
    }
}
