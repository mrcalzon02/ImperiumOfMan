using System;
using System.Collections.Generic;
using System.Linq;
using MGSC;
using ImperiumOfMan.QuestTracking;

namespace ImperiumOfMan
{
    public static partial class Plugin
    {
        private static bool QuestTrackerEnabled => ImperialSetting(QuestTrackerApi.SettingKey,
            QuestTrackerApi.EnabledByDefault ? 1 : 0) != 0;

        [Hook(ModHookType.AfterSpaceLoaded)]
        public static void ResetQuestTrackerProviderState(IModContext context) => QuestTrackerApi.BeginCampaign();

        private static string QuestLabel(string key, string fallback) =>
            Localization.HasKey(key) ? Localization.Get(key) : fallback;

        private static string QuestFactionName(string id) => string.IsNullOrEmpty(id) ? "Unassigned" :
            QuestLabel("faction." + id + ".name", id);

        private static string QuestStationName(string id) => string.IsNullOrEmpty(id) ? "Not specified" :
            QuestLabel("station." + id + ".name", id);

        private sealed class KnownQuest
        {
            internal string Campaign, Issuer, Details;
            internal string Activation, Outcome;
            internal int Order;
            internal readonly List<QuestRequirementGroup> Groups = new();
            internal readonly List<QuestRequirementGroup> CompletionGroups = new();
            internal readonly Dictionary<string, QuestRequirementTruth> Truth = new(StringComparer.Ordinal);
            internal QuestDisplayStatus Status = QuestDisplayStatus.Unknown;
            internal string Reason = "Not offered by the game.";
            internal void Requirement(string id, string label, QuestRequirementKind kind, bool met, string related = null)
            {
                Groups.Add(new QuestRequirementGroup(QuestRequirementMode.All, new QuestRequirement(id, label, kind, related)));
                Truth[id] = met ? QuestRequirementTruth.Met : QuestRequirementTruth.Unmet;
            }
        }

        private static IReadOnlyList<QuestTrackerEntry> BuildQuestTrackerCatalog()
        {
            var game = SingletonMonoBehaviour<SpaceGameMode>.Instance;
            var triggers = game.Get<StoryTriggers>();
            var factions = game.Get<Factions>();
            var missions = game.Get<Missions>();
            var stations = game.Get<Stations>();
            var offered = missions.Values.Where(m => m.IsStoryMission && !string.IsNullOrEmpty(m.StoryId))
                .GroupBy(m => m.StoryId, StringComparer.Ordinal)
                .ToDictionary(g => g.Key, g => g.OrderBy(m => m.IsBlocked).First(), StringComparer.Ordinal);
            var known = new Dictionary<string, KnownQuest>(StringComparer.Ordinal);

            void Campaign(string factionId, string title, CampaignQuest[] chain)
            {
                var faction = factions.Get(factionId, logMissing: false);
                string previous = null;
                for (int i = 0; i < chain.Length; i++)
                {
                    string id = CampaignQuestId(factionId, chain[i]);
                    Add(id, false);
                    if (CampaignRoutes.ContainsKey(id)) Add(CampaignRouteId(id), true);
                    previous = id;

                    void Add(string story, bool alternate)
                    {
                        var info = new KnownQuest { Campaign = title, Order = i + 1 };
                        if (previous != null)
                        {
                            var alternatives = new List<QuestRequirement> { new("previous", "Complete the preceding mission",
                                QuestRequirementKind.QuestCompletion, QuestTrackerApi.NativeKey(previous)) };
                            info.Truth["previous"] = triggers.FinishedStoryMissions.Contains(previous) ? QuestRequirementTruth.Met : QuestRequirementTruth.Unmet;
                            if (CampaignRoutes.ContainsKey(previous))
                            {
                                string alt = CampaignRouteId(previous);
                                alternatives.Add(new("previous_alternate", "Or complete its alternate route",
                                    QuestRequirementKind.QuestCompletion, QuestTrackerApi.NativeKey(alt)));
                                info.Truth["previous_alternate"] = triggers.FinishedStoryMissions.Contains(alt) ? QuestRequirementTruth.Met : QuestRequirementTruth.Unmet;
                            }
                            info.Groups.Add(new(QuestRequirementMode.Any, alternatives.ToArray()));
                        }
                        info.Requirement("standing", "Campaign standing: at least +25 with " + QuestFactionName(factionId),
                            QuestRequirementKind.Reputation, HasCampaignStanding(faction));
                        if (CampaignRoutes.TryGetValue(id, out var route))
                            info.Requirement("route", alternate ? "Alternate route selected" : "Standard route selected",
                                QuestRequirementKind.Branch, triggers.IsPassed(CampaignEndingTrigger(route.PrecedingMission)) == alternate);
                        if (faction == null || !factions.IsEnabledFaction(faction))
                        { info.Status = QuestDisplayStatus.Blocked; info.Reason = "Quest faction unavailable."; }
                        else if (CampaignRoutes.ContainsKey(id) && ResolveCampaignMission(triggers, id) != story && CampaignStepFinished(triggers, id))
                        { info.Status = QuestDisplayStatus.AlternateNotSelected; info.Reason = "Another route was completed."; }
                        else if (!HasCampaignStanding(faction))
                        { info.Status = QuestDisplayStatus.Locked; info.Reason = "Requires +25 standing with " + QuestFactionName(factionId) + "."; }
                        else if (faction.QuestlineId == id && ResolveCampaignMission(triggers, id) == story && !CampaignStepFinished(triggers, id))
                        { info.Status = QuestDisplayStatus.Eligible; info.Reason = "Current campaign step; waiting for a mission offer."; }
                        else if (previous != null && !CampaignStepFinished(triggers, previous))
                        { info.Status = QuestDisplayStatus.Locked; info.Reason = "Complete the previous campaign mission."; }
                        known[story] = info;
                    }
                }
            }

            Campaign(ItemCategory, "The Inner Writ", ImperialCampaign);
            Campaign(ChaosFaction, "The Starless March", UndividedCampaign);
            HeresyMission prior = null;
            foreach (var m in HeresyCampaign.Missions)
            {
                var info = new KnownQuest { Campaign = "The Writ of Heresy", Order = m.Number, Issuer = m.IssuerLabel,
                    Details = "Endgame encounter\nOpposing forces: " + m.Encounter.ForceName +
                        "\nCombat decks: " + m.CombatDeckCount +
                        "\nEnemy equipment tier: " + (m.MinimumTier == m.MaximumTier ? m.MaximumTier.ToString() :
                            m.MinimumTier + "–" + m.MaximumTier) + "\nEquipment tier describes the garrison, not player progression." };
                if (prior == null)
                {
                    if (_heresyFixtureOnly)
                    {
                        info.Groups.Add(new QuestRequirementGroup(QuestRequirementMode.Any,
                            new QuestRequirement("inner_writ", "Complete the Inner Writ", QuestRequirementKind.QuestCompletion,
                                QuestTrackerApi.NativeKey(ItemCategory + "_quest_one_standard")),
                            new QuestRequirement("fixture", "Authorized disposable test fixture", QuestRequirementKind.Custom)));
                        info.Truth["inner_writ"] = triggers.IsPassed(HeresyCampaign.Prerequisite) ? QuestRequirementTruth.Met : QuestRequirementTruth.Unmet;
                        info.Truth["fixture"] = HeresyPassed(triggers)(HeresyCampaign.FixturePrerequisite) ? QuestRequirementTruth.Met : QuestRequirementTruth.Unmet;
                    }
                    else info.Requirement("inner_writ", "Complete the Inner Writ", QuestRequirementKind.QuestCompletion,
                        triggers.IsPassed(HeresyCampaign.Prerequisite), QuestTrackerApi.NativeKey(ItemCategory + "_quest_one_standard"));
                }
                else info.Requirement("evidence", "Previous mission evidence verified", QuestRequirementKind.QuestCompletion,
                    triggers.IsPassed(prior.EvidenceTrigger), QuestTrackerApi.NativeKey(prior.Id));
                info.Requirement("declaration", "Declaration of heresy in effect", QuestRequirementKind.StoryTrigger,
                    triggers.IsPassed(HeresyCampaign.Declaration));
                if (triggers.IsPassed(m.EvidenceTrigger))
                { info.Status = QuestDisplayStatus.Completed; info.Reason = "Evidence verified."; }
                else if (HeresyCampaign.CanLaunch(m.Id, HeresyPassed(triggers)))
                { info.Status = QuestDisplayStatus.Eligible; info.Reason = "Current investigation step; waiting for its offer."; }
                else { info.Status = QuestDisplayStatus.Locked; info.Reason = "Previous evidence or declaration required."; }
                known[m.Id] = info;
                prior = m;
            }

            var authoredStories = new HashSet<string>(known.Keys, StringComparer.Ordinal);
            var nativeStrategies = BuildNativeQuestStrategies(game, known, offered);
            var external = QuestTrackerApi.ReadSnapshot();
            var augments = external.Where(x => !string.IsNullOrEmpty(x.Definition.NativeStoryId))
                .ToDictionary(x => x.Definition.NativeStoryId, StringComparer.Ordinal);
            var used = new HashSet<string>(StringComparer.Ordinal);
            var result = new List<QuestTrackerEntry>();
            foreach (var record in Data.StoryMissions.Records)
            {
                if (record == null || string.IsNullOrEmpty(record.Id)) continue;
                try
                {
                    string id = record.Id;
                    // Native IDs may include punctuation beyond public provider IDs.
                    // Preserve the real native key and the registered provider alias, if present.
                    known.TryGetValue(id, out var info);
                    info ??= new KnownQuest();
                    augments.TryGetValue(id, out var supplement);
                    var ext = supplement?.Definition;
                    string local = ext?.Id ?? "story";
                    string faction = record.BeneficiaryFactionId;
                    string station = offered.TryGetValue(id, out var mission) ? mission.StationId : record.StationId;
                    bool nativeActivation = supplement == null && !authoredStories.Contains(id);
                    string launchBlock = nativeActivation ? DescribeNativeStoryLaunch(game, info, record, mission) : null;
                    string rewards = string.IsNullOrEmpty(ext?.Rewards) ? QuestStoryRewards(record, mission) : ext.Rewards;
                    string objective = string.IsNullOrEmpty(ext?.Objective) ? DescribeStoryObjectives(record) : ext.Objective;
                    var definition = new QuestDefinition(local, QuestLabel("story." + id + ".name",
                        id == "tutorial_1_defense" ? "Defend the Magnum" : id),
                        factionId: faction, campaign: !string.IsNullOrEmpty(ext?.Campaign) ? ext.Campaign : info?.Campaign ?? QuestFactionName(faction),
                        issuer: !string.IsNullOrEmpty(ext?.Issuer) ? ext.Issuer : info?.Issuer, stationId: station,
                        objective: objective,
                        details: !string.IsNullOrEmpty(ext?.Details) ? ext.Details : info.Details, rewards: rewards, nativeStoryId: id,
                        opponentFactionId: record.VictimFactionId, iconFactionId: ext?.IconFactionId,
                        order: ext != null && ext.Order > 0 ? ext.Order : info?.Order ?? 0,
                        requirements: ext != null ? ext.RequirementGroups : info?.Groups);
                    QuestDisplayStatus status = supplement?.State.Status ?? info?.Status ?? QuestDisplayStatus.Unknown;
                    string reason = supplement?.State.Reason ?? info.Reason;
                    var truth = supplement != null ? supplement.State.Requirements.ToDictionary(p => p.Key, p => p.Value, StringComparer.Ordinal) :
                        info?.Truth ?? new Dictionary<string, QuestRequirementTruth>(StringComparer.Ordinal);
                    // Native completion and the actual current offer take precedence over supplemental claims.
                    if (triggers.FinishedStoryMissions.Contains(id))
                    { status = QuestDisplayStatus.Completed; reason = "Completed in this campaign."; }
                    else if (mission != null)
                    {
                        status = mission.IsBlocked ? QuestDisplayStatus.Blocked : QuestDisplayStatus.Available;
                        reason = mission.IsBlocked ? launchBlock ?? "The operation is temporarily blocked at " + QuestStationName(station) + "."
                            : launchBlock ?? "Open the operation at " + QuestStationName(station) + ".";
                    }
                    else if (status != QuestDisplayStatus.Completed && !string.IsNullOrEmpty(station) &&
                        status == QuestDisplayStatus.Eligible &&
                        (stations.Get(station, logMissing: false) == null || StationSystem.IsStationDeleted(stations, station)))
                    { status = QuestDisplayStatus.Blocked; reason = QuestStationName(station) + " is currently unavailable."; }
                    result.Add(new QuestTrackerEntry(QuestTrackerApi.NativeKey(id), supplement?.ProviderId ?? "native",
                        definition, new QuestState(local, status, reason, truth),
                        supplement == null ? info.CompletionGroups : null, nativeActivation,
                        nativeActivation ? info.Activation : null, nativeActivation ? info.Outcome : null,
                        rewardPools: supplement == null ? QuestStoryRewardPools(record, mission) : null,
                        requiredItems: QuestStoryRequiredItems(record),
                        rewardItems: string.IsNullOrEmpty(ext?.Rewards) ? QuestStoryRewardItems(record, mission) : null,
                        poolItems: supplement == null ? QuestStoryPoolItems(record, mission) : null));
                    if (supplement != null) used.Add(supplement.Key);
                }
                catch (ArgumentException error)
                {
                    // An unusually shaped third-party record must not break the entire screen.
                    UnityEngine.Debug.LogWarning("[Cvar_ImperiumOfMan] Quest tracker record skipped: " + record.Id + " | " + error.Message);
                }
            }
            // Providers can publish entirely script-driven missions, even with no native story record.
            result.AddRange(nativeStrategies);
            result.AddRange(external.Where(x => !used.Contains(x.Key)));
            return result.AsReadOnly();
        }
    }
}
