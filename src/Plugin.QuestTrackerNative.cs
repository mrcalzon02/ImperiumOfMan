using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using MGSC;
using ImperiumOfMan.QuestTracking;

namespace ImperiumOfMan
{
    public static partial class Plugin
    {
        // Verified against the installed game's native API audit (46316779985).
        // Never invoke QuestlineSystem.AdvanceQuestline, StoryProgressionStep,
        // JumpToQuestline or any scenario. This adapter only reads records/state.
        private sealed class NativeStrategyRoute
        {
            internal FactionQuestlineRecord Step;
            internal FactionStrategyRecord Strategy;
            internal int Index;
            internal float Weight;
            internal string EntryKey => QuestTrackerApi.NativeStrategyKey(Step.Id, Strategy.Id, false);
            internal string ResolveKey => QuestTrackerApi.NativeStrategyKey(Step.Id, Strategy.Id, true);
            internal string RepresentativeStory;
            internal string QuestKey => RepresentativeStory == null ? ResolveKey : QuestTrackerApi.NativeKey(RepresentativeStory);
            internal readonly HashSet<string> CompletionLinks = new(StringComparer.Ordinal);
        }

        private static string QuestItemName(string id) => QuestLabel("item." + id + ".name", id);
        private static string QuestStoryName(string id) => QuestLabel("story." + id + ".name", id);
        private static string NativeStrategyName(FactionStrategyRecord r) => QuestLabel("strategy." + r.Tag + ".name", r.Tag);
        private static QuestRequirementTruth NativeTruth(bool? value) => !value.HasValue ? QuestRequirementTruth.Unknown :
            value.Value ? QuestRequirementTruth.Met : QuestRequirementTruth.Unmet;

        private static readonly Dictionary<string, string> NativeQuestDisplayAliases = new(StringComparer.Ordinal);

        private static IReadOnlyList<QuestTrackerEntry> BuildNativeQuestStrategies(SpaceGameMode game,
            Dictionary<string, KnownQuest> known, Dictionary<string, Mission> offered)
        {
            var factions = game.Get<Factions>();
            var stations = game.Get<Stations>();
            var triggers = game.Get<StoryTriggers>();
            var now = game.Get<SpaceTime>().Time;
            var cargo = game.Get<MagnumCargo>();
            var mercs = game.Get<Mercenaries>();
            var progression = game.Get<MagnumProgression>();
            var itemCounts = new Dictionary<string, int>(StringComparer.Ordinal);
            int CountItem(string id)
            {
                if (!itemCounts.TryGetValue(id, out int count))
                    itemCounts[id] = count = MagnumCargoSystem.CountPlayerItems(cargo, mercs, id);
                return count;
            }

            // Preserve native record order per faction. Weighted alternatives are
            // separate routes; never infer a chain from sorted IDs.
            var routes = new List<NativeStrategyRoute>();
            var chains = Data.FactionQuestlines.Records.Where(r => r != null && !string.IsNullOrEmpty(r.FactionId))
                .GroupBy(r => r.FactionId, StringComparer.Ordinal)
                .ToDictionary(g => g.Key, g => g.ToArray(), StringComparer.Ordinal);
            foreach (var chain in chains.Values)
                for (int index = 0; index < chain.Length; index++)
                {
                    var step = chain[index];
                    // The mod's explicitly authored campaign adapters already handle their branches.
                    if (string.IsNullOrEmpty(step.Id) || known.ContainsKey(step.Id) ||
                        step.Id.EndsWith(FactionQuestlineRecord.ENDGAME_LOOP_POSTFIX, StringComparison.Ordinal)) continue;
                    foreach (var choice in (step.Strategies ?? new List<Tuple<float, string>>())
                        .Where(c => c != null && c.Item1 > 0 && !string.IsNullOrEmpty(c.Item2))
                        .GroupBy(c => c.Item2, StringComparer.Ordinal).Select(g => g.First()))
                    {
                        var strategy = Data.FactionStrategies.GetRecord(choice.Item2);
                        if (strategy == null) continue;
                        routes.Add(new NativeStrategyRoute { Step = step, Strategy = strategy, Index = index, Weight = choice.Item1 });
                    }
                }
            // Fold native mission-only phases into their story card where the
            // association is unique. Shared or compound objectives keep one
            // actual quest card, never two implementation-marker cards.
            var storyIds = new HashSet<string>(Data.StoryMissions.Records.Where(r => r != null)
                .Select(r => r.Id), StringComparer.Ordinal);
            foreach (var route in routes)
            {
                string representative = NativeQuestPresentation.SingleMission(
                    (route.Strategy.WinConditions ?? new List<PerkParameter>()).Where(x => x != null)
                        .Select(x => (x.Name, x.StrVal)),
                    route.Strategy.RunMissionsOnStart ?? new List<string>());
                if (representative != null && storyIds.Contains(representative) && !known.ContainsKey(representative))
                    route.RepresentativeStory = representative;
            }
            foreach (var group in routes.Where(r => r.RepresentativeStory != null)
                .GroupBy(r => r.RepresentativeStory, StringComparer.Ordinal).Where(g => g.Count() > 1))
                foreach (var route in group) route.RepresentativeStory = null;
            NativeQuestDisplayAliases.Clear();
            foreach (var route in routes)
            {
                NativeQuestDisplayAliases[route.EntryKey] = route.QuestKey;
                NativeQuestDisplayAliases[route.ResolveKey] = route.QuestKey;
            }
            var byStep = routes.ToLookup(r => r.Step.Id, StringComparer.Ordinal);
            var producers = Data.StoryMissions.Records.Where(r => r != null && !string.IsNullOrEmpty(r.Id))
                .SelectMany(r => (r.AddTriggersOnCompletion ?? new List<string>()).Where(t => !string.IsNullOrEmpty(t))
                    .Select(t => (Trigger: t, Story: r.Id)))
                .ToLookup(x => x.Trigger, x => x.Story, StringComparer.Ordinal);
            var launches = new Dictionary<string, List<(NativeStrategyRoute Route, bool Success)>>(StringComparer.Ordinal);
            var result = new List<QuestTrackerEntry>();
            foreach (var route in routes)
            {
                try
                {
                    var faction = factions.Get(route.Step.FactionId, logMissing: false);
                    bool active = faction != null && faction.QuestlineId == route.Step.Id && faction.CurrentStrategy == route.Strategy.Id;
                    bool alternative = faction != null && faction.QuestlineId == route.Step.Id && !active;
                    var entryGroups = new List<QuestRequirementGroup>();
                    var entryTruth = new Dictionary<string, QuestRequirementTruth>(StringComparer.Ordinal);
                    var inbound = new List<NativeQuestCondition>();
                    var chain = chains[route.Step.FactionId];
                    if (route.Index > 0)
                    {
                        var preceding = chain[route.Index - 1];
                        foreach (var previous in byStep[preceding.Id])
                            inbound.Add(new NativeQuestCondition(new QuestRequirement("entry_" + inbound.Count,
                                string.IsNullOrEmpty(preceding.NextStepOnFail)
                                    ? "Normal progression after " + NativeStrategyName(previous.Strategy) + " (success or unredirected failure)"
                                    : "Normal progression after successful " + NativeStrategyName(previous.Strategy),
                                QuestRequirementKind.Branch, previous.QuestKey), QuestRequirementTruth.Unknown, true));
                    }
                    foreach (var failed in routes.Where(r => r.Step.FactionId == route.Step.FactionId &&
                        r.Step.NextStepOnFail == route.Step.Id && r.Step.Id != route.Step.Id))
                        inbound.Add(new NativeQuestCondition(new QuestRequirement("entry_" + inbound.Count,
                            "Failure redirect from " + NativeStrategyName(failed.Strategy), QuestRequirementKind.Branch,
                            failed.QuestKey), QuestRequirementTruth.Unknown, true));
                    NativeQuestConditionGroups.Pack(inbound.Where(x => x.Requirement.RelatedQuestKey != route.QuestKey), entryGroups, entryTruth);
                    var entryStatus = active ? QuestDisplayStatus.Active : alternative ? QuestDisplayStatus.AlternateNotSelected :
                        faction == null || !factions.IsEnabledFaction(faction) ? QuestDisplayStatus.Blocked : QuestDisplayStatus.Unknown;
                    string entryReason = active ? "This is the faction's current quest." :
                        alternative ? "The faction selected an alternate quest." :
                        entryStatus == QuestDisplayStatus.Blocked ? "The quest faction is unavailable." :
                        "Quest history is not fully recorded by the game.";
                    string campaign = QuestFactionName(route.Step.FactionId) + " · Quests";
                    string name = NativeStrategyName(route.Strategy);
                    var completionGroups = new List<QuestRequirementGroup>();
                    var completionTruth = new Dictionary<string, QuestRequirementTruth>(StringComparer.Ordinal);

                    List<NativeQuestCondition> Decode(List<PerkParameter> parameters, string prefix)
                    {
                        var source = parameters ?? new List<PerkParameter>();
                        var rows = new List<NativeQuestCondition>();
                        // ItemTraitSystem companion values are operands, not separate prerequisites.
                        // Missing operands are reported as unknown, not silently treated as satisfied.
                        PerkParameter Arg(string n) => source.FirstOrDefault(x => x != null && x.Name == n);
                        Faction Other(string id) => string.IsNullOrEmpty(id) ? null : factions.Get(id, logMissing: false);
                        string UniqueTriggerProducer(string trigger)
                        {
                            var ids = producers[trigger].Distinct(StringComparer.Ordinal).Take(2).ToArray();
                            return ids.Length == 1 ? QuestTrackerApi.NativeKey(ids[0]) : null;
                        }
                        foreach (var c in source)
                        {
                            if (c == null || string.IsNullOrEmpty(c.Name)) continue;
                            string label = null, related = null;
                            bool? value = null;
                            var kind = QuestRequirementKind.Custom;
                            string id = c.StrVal ?? "";
                            var progress = faction?.StratProgData;
                            bool hasProgress = active && progress != null;
                            var targetFaction = Other(id);
                            switch (c.Name)
                            {
                                case "SFaction": case "IReceiveItemCount": case "IMissionsCompletedCount":
                                case "IFactionWarMissionsCount": case "ILocationCaptureCount":
                                case "ILocationCaptureTotal": case "IStrategyDurationMax": case "FPowerInitialMin":
                                    continue;
                                case "SFinishMission": case "SFinishMissionAny":
                                    label = "Complete " + QuestStoryName(id); kind = QuestRequirementKind.QuestCompletion;
                                    related = id.Length > 0 ? QuestTrackerApi.NativeKey(id) : null;
                                    value = id.Length > 0 ? triggers.FinishedStoryMissions.Contains(id) : (bool?)null; break;
                                case "SMissionExists":
                                    label = "Mission offered: " + QuestStoryName(id); kind = QuestRequirementKind.StoryTrigger;
                                    related = id.Length > 0 ? QuestTrackerApi.NativeKey(id) : null;
                                    value = id.Length > 0 ? offered.ContainsKey(id) : (bool?)null; break;
                                case "IReputation":
                                    string owner = Arg("SFaction")?.StrVal ?? route.Step.FactionId;
                                    var standing = Other(owner);
                                    label = "Standing with " + QuestFactionName(owner) + " ≥ " + c.IntVal; kind = QuestRequirementKind.Reputation;
                                    value = standing == null ? (bool?)null : standing.PlayerReputation >= c.IntVal; break;
                                case "SStoryTrigger":
                                    label = "Story trigger: " + id; kind = QuestRequirementKind.StoryTrigger;
                                    related = UniqueTriggerProducer(id); value = triggers.IsPassed(id); break;
                                case "SNoStoryTrigger":
                                    label = "Story trigger must not have occurred: " + id; kind = QuestRequirementKind.StoryTrigger;
                                    value = !triggers.IsPassed(id); break;
                                case "SStoryTriggerContains":
                                    label = "Story trigger containing: " + id; kind = QuestRequirementKind.StoryTrigger;
                                    value = id.Length > 0 ? triggers.HasPassedTriggerContains(id) : (bool?)null; break;
                                case "SStationDestroyed":
                                    label = "Station destroyed: " + QuestStationName(id);
                                    value = StationSystem.IsStationDeleted(stations, id); break;
                                case "SProxyFaction":
                                    label = "Proxy corporation: " + QuestFactionName(id);
                                    value = progression.GetDepartment<ProxyCorpDepartment>()?.ProxyFactionId == id; break;
                                case "SAliveFaction": case "SDestroyedFaction":
                                    label = QuestFactionName(id) + (c.Name == "SAliveFaction" ? " remains active" : " is locked/destroyed");
                                    value = c.Name == "SAliveFaction" ? !factions.LockedFactions.Contains(id) : factions.LockedFactions.Contains(id); break;
                                case "SFactionDestroyed":
                                    label = QuestFactionName(id) + " owns no stations";
                                    value = targetFaction == null ? (bool?)null : !stations.Values.Any(s => s.OwnerFactionId == id); break;
                                case "SPlayerHasItem": case "SReceiveItem":
                                    var itemCount = Arg("IReceiveItemCount");
                                    label = (c.Name == "SPlayerHasItem" ? "Possess " : "Deliver ") +
                                        (itemCount == null ? "" : itemCount.IntVal + " × ") + QuestItemName(id); kind = QuestRequirementKind.Item;
                                    if (itemCount != null)
                                    {
                                        if (c.Name == "SPlayerHasItem") value = CountItem(id) >= itemCount.IntVal;
                                        else if (hasProgress) value = progress.ReceivedItems.TryGetValue(id, out var received) && received >= itemCount.IntVal;
                                    }
                                    break;
                                case "IGainPower":
                                    label = "Gain " + c.IntVal + " faction power during this quest";
                                    if (hasProgress) value = faction.Power - progress.Power >= c.IntVal; break;
                                case "IGainTechLevels":
                                    label = "Gain " + c.IntVal + " technology levels during this quest";
                                    if (hasProgress) value = faction.CurrentTechLevel - progress.TechLevel >= c.IntVal; break;
                                case "FGainReputation":
                                    label = "Gain " + c.FloatVal.ToString("0.##", CultureInfo.InvariantCulture) + " reputation during this quest";
                                    kind = QuestRequirementKind.Reputation;
                                    if (hasProgress) value = faction.PlayerReputation - progress.Reputation >= c.FloatVal; break;
                                case "ICaptureStations":
                                    label = "Capture " + c.IntVal + " stations during this quest";
                                    if (hasProgress) value = progress.StationsCaptured >= c.IntVal; break;
                                case "SMissionsCompleted":
                                    var missionCount = Arg("IMissionsCompletedCount");
                                    label = "Complete " + (missionCount == null ? "" : missionCount.IntVal + " ") + id + " missions";
                                    if (hasProgress && missionCount != null) value = progress.MissionsOfType.TryGetValue(id, out var completed) && completed >= missionCount.IntVal;
                                    break;
                                case "SFactionWarVictim":
                                    var warCount = Arg("IFactionWarMissionsCount");
                                    label = "Complete " + (warCount == null ? "" : warCount.IntVal + " ") + "missions against " + QuestFactionName(id);
                                    if (hasProgress && warCount != null) value = progress.MissionsAgainst.TryGetValue(id, out var wars) && wars >= warCount.IntVal;
                                    break;
                                case "SLocationCapture":
                                    var captureCount = Arg("ILocationCaptureCount");
                                    var captureTotal = Arg("ILocationCaptureTotal");
                                    label = "Capture " + (captureCount?.IntVal ?? captureTotal?.IntVal ?? 0) + " stations at " +
                                        QuestLabel("spaceobject." + id + ".name", id);
                                    if (hasProgress && captureCount != null) value = progress.StationsCaptured >= captureCount.IntVal;
                                    else if (hasProgress && captureTotal != null)
                                        value = stations.Values.Count(s => s.OwnerFactionId == faction.Id &&
                                            s.SpaceObjectId == progress.StationsCapturedSOFilter) >= captureTotal.IntVal;
                                    break;
                                case "IStrategyDurationMin":
                                    label = "Wait for the quest's assigned duration"; kind = QuestRequirementKind.Time;
                                    if (hasProgress) value = now >= progress.StrategyEndTime; break;
                                case "IAwaitingDays":
                                    label = "Wait " + c.IntVal + " days after starting this quest"; kind = QuestRequirementKind.Time;
                                    if (active) value = triggers.HasTimeEventElapsed(route.Step.Id, c.IntVal, now); break;
                                case "FPowerThreshold":
                                    var powerId = Arg("SFaction")?.StrVal;
                                    var powerFaction = Other(powerId);
                                    var floor = Arg("FPowerInitialMin")?.FloatVal ?? 0f;
                                    label = QuestFactionName(powerId) + " power below its recorded threshold";
                                    if (powerFaction != null) value = !(triggers.TakeFactionPowerStamp(powerId) * c.FloatVal < powerFaction.Power && floor < powerFaction.Power);
                                    break;
                                case "SFactionPowerLessThan":
                                    var comparison = Arg("SFaction")?.StrVal; var other = Other(comparison);
                                    label = QuestFactionName(id) + " power below " + QuestFactionName(comparison);
                                    if (targetFaction != null && other != null) value = targetFaction.Power < other.Power; break;
                                case "ICorpBadReputationCount":
                                    label = "Bad reputation with " + c.IntVal + " corporations";
                                    // Reviewed FactionSystem.CorpBadReputationCheck: count all Corp
                                    // factions whose reputation is below zero, including locked ones.
                                    value = factions.Values.Count(x => x.FactionType == FactionType.Corp && x.PlayerReputation < 0f) >= c.IntVal;
                                    break;
                                case "BEndless":
                                    label = "Ongoing quest (no ordinary completion condition)"; value = false; break;
                                default:
                                    label = "Unrecognized native condition: " + c.Name; break;
                            }
                            if (label == null) continue;
                            if (label.Length > 480) label = label.Substring(0, 480) + "…";
                            rows.Add(new NativeQuestCondition(new QuestRequirement(prefix + rows.Count, label, kind, related),
                                NativeTruth(value), c.Name == "SFinishMissionAny"));
                        }
                        return rows;
                    }

                    var win = Decode(route.Strategy.WinConditions, "win_");
                    foreach (var condition in win)
                        if (!string.IsNullOrEmpty(condition.Requirement.RelatedQuestKey))
                            route.CompletionLinks.Add(condition.Requirement.RelatedQuestKey);
                    NativeQuestConditionGroups.Pack(win.Where(x => x.Requirement.RelatedQuestKey != route.QuestKey),
                        completionGroups, completionTruth);
                    string ExplainFailure(List<PerkParameter> conditions, string prefix)
                    {
                        var values = Decode(conditions, prefix);
                        if (values.Count == 0) return "None declared.";
                        return string.Join("; ", values.Where(x => !x.IsAlternative).Select(x => x.Requirement.Label)
                            .Concat(values.Any(x => x.IsAlternative) ? new[] { "ANY: " + string.Join(" OR ",
                                values.Where(x => x.IsAlternative).Select(x => x.Requirement.Label)) } : Array.Empty<string>()));
                    }
                    string details = "Quest objectives are distinct from unlock requirements.\n" +
                        "Failure conditions: " + ExplainFailure(route.Strategy.FailConditions, "fail_") + "\n" +
                        "Instant failure: " + ExplainFailure(route.Strategy.InstantFailConditions, "instant_") + "\n" +
                        "On failure: " + (string.IsNullOrEmpty(route.Step.NextStepOnFail) ? "Continue along the normal questline" : "Follow the alternate quest route");
                    if (details.Length > 8192) details = details.Substring(0, 8191) + "…";
                    // Do not infer completion from later quest position: failure and
                    // native jumps may also advance. Story completion is authoritative.
                    foreach (var pair in completionTruth) entryTruth[pair.Key] = pair.Value;
                    if (route.RepresentativeStory != null)
                    {
                        var info = new KnownQuest { Campaign = campaign, Order = route.Index * 4 + 2,
                            Issuer = QuestFactionName(route.Step.FactionId), Details = details,
                            Status = entryStatus, Reason = entryReason };
                        info.Groups.AddRange(entryGroups);
                        info.CompletionGroups.AddRange(completionGroups);
                        foreach (var pair in entryTruth) info.Truth[pair.Key] = pair.Value;
                        known[route.RepresentativeStory] = info;
                    }
                    else
                    {
                        string objective = QuestLabel("strategy." + route.Strategy.Tag + ".desc", "Complete the listed quest objectives.");
                        result.Add(new QuestTrackerEntry(route.QuestKey, "native",
                            new QuestDefinition("quest", name, factionId: route.Step.FactionId, campaign: campaign,
                                issuer: QuestFactionName(route.Step.FactionId), objective: objective,
                                details: details, order: route.Index * 4 + 3, requirements: entryGroups),
                            new QuestState("quest", entryStatus, entryReason, entryTruth), completionGroups));
                    }
                    AddLaunches(route.Strategy.RunMissionsOnStart, false);
                    AddLaunches(route.Strategy.RunMissionsOnSuccess, true);
                    // Win-condition mission references are already linked TO resolution.
                    // Never reverse those edges to make a mission depend on itself.
                    void AddLaunches(List<string> ids, bool success)
                    {
                        foreach (var id in ids ?? new List<string>())
                        {
                            if (string.IsNullOrEmpty(id) || id == route.RepresentativeStory || known.ContainsKey(id)) continue;
                            if (!launches.TryGetValue(id, out var list))
                                launches[id] = list = new List<(NativeStrategyRoute, bool)>();
                            list.Add((route, success));
                        }
                    }
                }
                catch (Exception error)
                {
                    UnityEngine.Debug.LogWarning("[Cvar_ImperiumOfMan] Native quest skipped: " + route.Step.Id + " | " + error.Message);
                }
            }

            foreach (var pair in launches)
            {
                if (known.ContainsKey(pair.Key)) continue;
                var info = new KnownQuest
                {
                    Campaign = QuestFactionName(pair.Value[0].Route.Step.FactionId) + " · Quests",
                    Order = pair.Value.Min(x => x.Route.Index * 4 + (x.Success ? 4 : 2)),
                    Status = QuestDisplayStatus.Unknown,
                    Reason = "Awaiting a quest offer from the game.",
                    Details = "Registered quest unlock paths; additional scripted routes may exist."
                };
                var links = pair.Value.GroupBy(x => (x.Route.QuestKey, x.Success))
                    .Select(g => g.First()).Select((link, index) => new NativeQuestCondition(
                        new QuestRequirement("launch_" + index, link.Success
                            ? "Offered after completing " + NativeStrategyName(link.Route.Strategy)
                            : "Offered when " + NativeStrategyName(link.Route.Strategy) + " begins",
                            QuestRequirementKind.Branch, NativeQuestPresentation.LaunchEdge(link.Route.QuestKey,
                                QuestTrackerApi.NativeKey(pair.Key), link.Success, link.Route.CompletionLinks)),
                        QuestRequirementTruth.Unknown, true));
                NativeQuestConditionGroups.Pack(links, info.Groups, info.Truth);
                known[pair.Key] = info;
            }
            return result.AsReadOnly();
        }

        private static void AppendDeclaredQuestItems(KnownQuest info, StoryMissionRecord record)
        {
            // The installed record declares ALL/ANY item lists and a locked scenario.
            // Their exact gating predicate still needs the StorySystem audit. Show the
            // declarations without claiming live eligibility from an unverified test.
            foreach (var pair in new[] { (Items: record.ItemsRequirement, Any: false), (Items: record.ItemsRequirementAny, Any: true) })
            {
                var ids = (pair.Items ?? new List<string>()).Where(id => !string.IsNullOrEmpty(id)).Distinct(StringComparer.Ordinal).ToArray();
                if (ids.Length == 0 || info.Groups.Count >= 32) continue;
                var rows = ids.Select((id, i) => new NativeQuestCondition(new QuestRequirement(
                    "declared_item_" + (pair.Any ? "any_" : "all_") + i,
                    "Declared item requirement: " + QuestItemName(id), QuestRequirementKind.Item),
                    QuestRequirementTruth.Unknown, pair.Any));
                NativeQuestConditionGroups.Pack(rows, info.Groups, info.Truth);
            }
        }
    }
}
