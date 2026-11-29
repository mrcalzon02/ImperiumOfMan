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
        }

        private static string QuestItemName(string id) => QuestLabel("item." + id + ".name", id);
        private static string QuestStoryName(string id) => QuestLabel("story." + id + ".name", id);
        private static string NativeStrategyName(FactionStrategyRecord r) => QuestLabel("strategy." + r.Tag + ".name", r.Tag);
        private static QuestRequirementTruth NativeTruth(bool? value) => !value.HasValue ? QuestRequirementTruth.Unknown :
            value.Value ? QuestRequirementTruth.Met : QuestRequirementTruth.Unmet;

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
                                QuestRequirementKind.Branch, previous.ResolveKey), QuestRequirementTruth.Unknown, true));
                    }
                    foreach (var failed in routes.Where(r => r.Step.FactionId == route.Step.FactionId &&
                        r.Step.NextStepOnFail == route.Step.Id && r.Step.Id != route.Step.Id))
                        inbound.Add(new NativeQuestCondition(new QuestRequirement("entry_" + inbound.Count,
                            "Failure redirect from " + NativeStrategyName(failed.Strategy), QuestRequirementKind.Branch,
                            failed.ResolveKey), QuestRequirementTruth.Unknown, true));
                    NativeQuestConditionGroups.Pack(inbound, entryGroups, entryTruth);
                    var entryStatus = active ? QuestDisplayStatus.Active : alternative ? QuestDisplayStatus.AlternateNotSelected :
                        faction == null || !factions.IsEnabledFaction(faction) ? QuestDisplayStatus.Blocked : QuestDisplayStatus.Unknown;
                    string entryReason = active ? "This is the faction's current questline and selected strategy." :
                        alternative ? "The faction selected another weighted strategy for this step." :
                        entryStatus == QuestDisplayStatus.Blocked ? "The quest faction is unavailable." :
                        "The native game does not retain a complete strategy-entry history.";
                    string campaign = QuestFactionName(route.Step.FactionId) + " · Native questline";
                    string name = NativeStrategyName(route.Strategy);
                    result.Add(new QuestTrackerEntry(route.EntryKey, "native",
                        new QuestDefinition("entry", "Enter: " + name, factionId: route.Step.FactionId, campaign: campaign,
                            issuer: QuestFactionName(route.Step.FactionId), objective: "Enter this faction strategy.",
                            details: "Native questline step " + (route.Index + 1) + ". Strategy selection weight: " +
                                route.Weight.ToString("0.##", CultureInfo.InvariantCulture) +
                                ". Other routes may be selected; this is not a guaranteed unlock.",
                            order: route.Index * 4 + 1, requirements: entryGroups),
                        new QuestState("entry", entryStatus, entryReason, entryTruth)));

                    var resolveGroups = new List<QuestRequirementGroup>
                    {
                        new(QuestRequirementMode.All, new QuestRequirement("entered", "Enter this strategy",
                            QuestRequirementKind.Branch, route.EntryKey))
                    };
                    var resolveTruth = new Dictionary<string, QuestRequirementTruth>(StringComparer.Ordinal)
                    { ["entered"] = active ? QuestRequirementTruth.Met : alternative ? QuestRequirementTruth.Unmet : QuestRequirementTruth.Unknown };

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
                                    label = "Gain " + c.IntVal + " faction power during this strategy";
                                    if (hasProgress) value = faction.Power - progress.Power >= c.IntVal; break;
                                case "IGainTechLevels":
                                    label = "Gain " + c.IntVal + " technology levels during this strategy";
                                    if (hasProgress) value = faction.CurrentTechLevel - progress.TechLevel >= c.IntVal; break;
                                case "FGainReputation":
                                    label = "Gain " + c.FloatVal.ToString("0.##", CultureInfo.InvariantCulture) + " reputation during this strategy";
                                    kind = QuestRequirementKind.Reputation;
                                    if (hasProgress) value = faction.PlayerReputation - progress.Reputation >= c.FloatVal; break;
                                case "ICaptureStations":
                                    label = "Capture " + c.IntVal + " stations during this strategy";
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
                                    label = "Wait for the strategy's assigned duration"; kind = QuestRequirementKind.Time;
                                    if (hasProgress) value = now >= progress.StrategyEndTime; break;
                                case "IAwaitingDays":
                                    label = "Wait " + c.IntVal + " days after entering this step"; kind = QuestRequirementKind.Time;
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
                                    // Defer exact predicate to the next native audit rather than
                                    // invoke an unreviewed method from the viewer.
                                    break;
                                case "BEndless":
                                    label = "Endless strategy (no ordinary success condition)"; value = false; break;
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
                    NativeQuestConditionGroups.Pack(win, resolveGroups, resolveTruth);
                    string ExplainFailure(List<PerkParameter> conditions, string prefix)
                    {
                        var values = Decode(conditions, prefix);
                        if (values.Count == 0) return "None declared.";
                        return string.Join("; ", values.Where(x => !x.IsAlternative).Select(x => x.Requirement.Label)
                            .Concat(values.Any(x => x.IsAlternative) ? new[] { "ANY: " + string.Join(" OR ",
                                values.Where(x => x.IsAlternative).Select(x => x.Requirement.Label)) } : Array.Empty<string>()));
                    }
                    string details = "Conditions shown below are strategy success requirements, not mission-entry requirements.\n" +
                        "Failure conditions: " + ExplainFailure(route.Strategy.FailConditions, "fail_") + "\n" +
                        "Instant failure: " + ExplainFailure(route.Strategy.InstantFailConditions, "instant_") + "\n" +
                        "Failure redirect: " + (string.IsNullOrEmpty(route.Step.NextStepOnFail) ? "Native next step" : route.Step.NextStepOnFail);
                    if (details.Length > 8192) details = details.Substring(0, 8191) + "…";
                    // Do not infer completion from a higher step number: native failure
                    // can also advance, and the game can jump to another step.
                    result.Add(new QuestTrackerEntry(route.ResolveKey, "native",
                        new QuestDefinition("resolve", "Resolve: " + name, factionId: route.Step.FactionId, campaign: campaign,
                            issuer: QuestFactionName(route.Step.FactionId), objective: "Meet the strategy's success conditions.",
                            details: details, order: route.Index * 4 + 3, requirements: resolveGroups),
                        new QuestState("resolve", entryStatus, active ? "Current strategy; success conditions are live." : entryReason, resolveTruth)));
                    AddLaunches(route.Strategy.RunMissionsOnStart, false);
                    AddLaunches(route.Strategy.RunMissionsOnSuccess, true);
                    // Win-condition mission references are already linked TO resolution.
                    // Never reverse those edges to make a mission depend on itself.
                    void AddLaunches(List<string> ids, bool success)
                    {
                        foreach (var id in ids ?? new List<string>())
                        {
                            if (string.IsNullOrEmpty(id) || known.ContainsKey(id)) continue;
                            if (!launches.TryGetValue(id, out var list))
                                launches[id] = list = new List<(NativeStrategyRoute, bool)>();
                            list.Add((route, success));
                        }
                    }
                }
                catch (Exception error)
                {
                    UnityEngine.Debug.LogWarning("[Cvar_ImperiumOfMan] Native quest strategy skipped: " + route.Step.Id + " | " + error.Message);
                }
            }

            foreach (var pair in launches)
            {
                if (known.ContainsKey(pair.Key)) continue;
                var info = new KnownQuest
                {
                    Campaign = QuestFactionName(pair.Value[0].Route.Step.FactionId) + " · Native questline",
                    Order = pair.Value.Min(x => x.Route.Index * 4 + (x.Success ? 4 : 2)),
                    Status = QuestDisplayStatus.Unknown,
                    Reason = "Awaiting native mission offer; strategy or scenario may control activation.",
                    Details = "The routes below are registered launch paths, not proof that all other paths are impossible."
                };
                var links = pair.Value.GroupBy(x => x.Success ? x.Route.ResolveKey : x.Route.EntryKey, StringComparer.Ordinal)
                    .Select(g => g.First()).Select((link, index) => new NativeQuestCondition(
                        new QuestRequirement("launch_" + index, link.Success
                            ? "Offered on success of " + NativeStrategyName(link.Route.Strategy)
                            : "Offered on start of " + NativeStrategyName(link.Route.Strategy),
                            QuestRequirementKind.Branch, link.Success ? link.Route.ResolveKey : link.Route.EntryKey),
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
