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
        // Match the installed QuestlineSystem and FactionSystem.StrategyUpdate.
        // Read the active save and current faction tables without advancing them.
        private sealed class NativeStrategyRoute
        {
            internal FactionQuestlineRecord Step;
            internal FactionStrategyRecord Strategy;
            internal int Index;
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
                        routes.Add(new NativeStrategyRoute { Step = step, Strategy = strategy, Index = index });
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
                .GroupBy(x => x.Trigger, StringComparer.Ordinal)
                .ToDictionary(g => g.Key, g => g.Select(x => x.Story).Distinct(StringComparer.Ordinal).ToArray(),
                    StringComparer.Ordinal);
            List<NativeQuestCondition> Decode(NativeStrategyRoute route, List<PerkParameter> parameters, string prefix, bool live)
            {
                var source = parameters ?? new List<PerkParameter>();
                var faction = factions.Get(route.Step.FactionId, logMissing: false);
                bool active = live && faction != null && faction.QuestlineId == route.Step.Id &&
                    faction.CurrentStrategy == route.Strategy.Id;
                var rows = new List<NativeQuestCondition>();
                // ItemTraitSystem companion values are operands, not separate prerequisites.
                // Missing operands are reported as unknown, not silently treated as satisfied.
                PerkParameter Arg(string n) => source.FirstOrDefault(x => x != null && x.Name == n);
                Faction Other(string id) => string.IsNullOrEmpty(id) ? null : factions.Get(id, logMissing: false);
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
                            label = "Reach " + c.IntVal + " reputation with " + QuestFactionName(owner); kind = QuestRequirementKind.Reputation;
                            value = standing == null ? (bool?)null : standing.PlayerReputation >= c.IntVal; break;
                        case "SStoryTrigger": case "SNoStoryTrigger": case "SStoryTriggerContains":
                            (label, related) = DescribeQuestTrigger(c, producers);
                            kind = QuestRequirementKind.StoryTrigger;
                            if (id.Length > 0)
                                value = c.Name == "SStoryTriggerContains" ? triggers.HasPassedTriggerContains(id) :
                                    triggers.IsPassed(id) == (c.Name == "SStoryTrigger");
                            break;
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
                            string location = QuestLabel("spaceobject." + id + ".name", id);
                            if (captureCount != null)
                            {
                                label = "Capture " + captureCount.IntVal + " station(s) for " + QuestFactionName(route.Step.FactionId) +
                                    " at " + location + " during this stage";
                                if (hasProgress) value = progress.StationsCaptured >= captureCount.IntVal;
                            }
                            else if (captureTotal != null)
                            {
                                string ownerId = route.Step.FactionId;
                                int held = stations.Values.Count(s => s.OwnerFactionId == ownerId &&
                                    s.SpaceObjectId == (hasProgress ? progress.StationsCapturedSOFilter : id));
                                label = QuestFactionName(ownerId) + " must control " + captureTotal.IntVal + " station(s) at " + location;
                                if (live) label += " (" + held + " now)";
                                value = held >= captureTotal.IntVal;
                            }
                            break;
                        case "IStrategyDurationMin":
                            var maximum = Arg("IStrategyDurationMax");
                            label = maximum == null || maximum.IntVal == c.IntVal
                                ? "Let " + QuestHours(c.IntVal) + " of game time pass"
                                : "Let the assigned timer run (" + QuestHours(c.IntVal) + " to " + QuestHours(maximum.IntVal) + ")";
                            kind = QuestRequirementKind.Time;
                            if (hasProgress)
                            {
                                value = now >= progress.StrategyEndTime;
                                if (value == false) label += " (" + QuestHours(Math.Ceiling((progress.StrategyEndTime - now).TotalHours)) + " left)";
                            }
                            break;
                        case "IAwaitingDays":
                            label = "Wait " + QuestHours(24d * c.IntVal) + " after this stage starts";
                            kind = QuestRequirementKind.Time;
                            if (active && triggers.TimeEventMap.TryGetValue(route.Step.Id, out DateTime started))
                            {
                                value = triggers.HasTimeEventElapsed(route.Step.Id, c.IntVal, now);
                                if (value == false) label += " (" + QuestHours(Math.Ceiling((started.AddDays(c.IntVal) - now).TotalHours)) + " left)";
                            }
                            break;
                        case "FPowerThreshold":
                            var powerId = Arg("SFaction")?.StrVal;
                            var powerFaction = Other(powerId);
                            var floor = Arg("FPowerInitialMin")?.FloatVal ?? 0f;
                            label = "Reduce " + QuestFactionName(powerId) + " power to " +
                                (c.FloatVal * 100).ToString("0.##", CultureInfo.InvariantCulture) +
                                "% of its recorded starting power or " + floor.ToString("0.##", CultureInfo.InvariantCulture) +
                                ", whichever is higher";
                            if (powerFaction != null)
                            {
                                float threshold = Math.Max(triggers.TakeFactionPowerStamp(powerId) * c.FloatVal, floor);
                                value = powerFaction.Power <= threshold;
                                if (live && triggers.TakeFactionPowerStamp(powerId) > 0)
                                    label += " (" + powerFaction.Power + " now, target " + Math.Floor(threshold) + ")";
                            }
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
                            label = "This stage continues indefinitely"; value = false; break;
                        default:
                            // The shipped evaluator ignores unknown parameters. In particular the
                            // Civil Resistance record spells SMissionsCompleted as SNissionCompleted.
                            continue;
                    }
                    if (label == null) continue;
                    if (label.Length > 480) label = label.Substring(0, 480) + "…";
                    rows.Add(new NativeQuestCondition(new QuestRequirement(prefix + rows.Count, label, kind, related),
                        NativeTruth(value), c.Name == "SFinishMissionAny"));
                }
                return rows;
            }

            string RouteName(NativeStrategyRoute route) => route.RepresentativeStory == null
                ? NativeStrategyName(route.Strategy) : QuestStoryName(route.RepresentativeStory);

            string WinAction(NativeStrategyRoute route) =>
                NativeQuestPresentation.DescribeConditions(Decode(route, route.Strategy.WinConditions, "win_", live: false),
                    "The stage advances automatically");

            string FailureAction(NativeStrategyRoute route, bool instant)
            {
                var conditions = instant ? route.Strategy.InstantFailConditions : route.Strategy.FailConditions;
                if (conditions == null || conditions.Count == 0) return "";
                string recipient = QuestPcpuRecipient(route.Strategy);
                if (!instant && recipient != null && conditions.Count == 2 &&
                    conditions.Any(c => c?.Name == "SNoStoryTrigger" && c.StrVal == PcpuHandoffPrefix + recipient) &&
                    conditions.Any(c => c?.Name == "SStoryTriggerContains" && c.StrVal == PcpuHandoffPrefix))
                    return QuestPcpuItemName() + " goes to a faction other than " +
                        QuestFactionName(recipient);
                return NativeQuestPresentation.DescribeConditions(Decode(route, conditions, "fail_", live: false),
                    "The game applies this failure automatically");
            }

            string NextStage(FactionQuestlineRecord step)
            {
                if (step == null) return "the end of the questline";
                if (step.Id.EndsWith(FactionQuestlineRecord.ENDGAME_LOOP_POSTFIX, StringComparison.Ordinal))
                    return "repeatable faction operations";
                var next = byStep[step.Id].ToArray();
                if (next.Length == 1)
                    return RouteName(next[0]);
                return next.Length == 0 ? "the next faction quest" :
                    string.Join(" or ", next.Select(RouteName).Distinct(StringComparer.Ordinal));
            }

            string Destination(NativeStrategyRoute route, FactionQuestlineRecord target) =>
                target?.Id == route.Step.Id ? "this stage restarts" : "the faction advances to " + NextStage(target);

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
                    void AddArrival(NativeStrategyRoute source, string label, bool success, bool instant = false)
                    {
                        if (source.QuestKey == route.QuestKey) return;
                        var conditions = success ? source.Strategy.WinConditions :
                            instant ? source.Strategy.InstantFailConditions : source.Strategy.FailConditions;
                        bool sourceCurrent = faction?.QuestlineId == source.Step.Id &&
                            faction.CurrentStrategy == source.Strategy.Id;
                        bool savedObjectives = success && conditions?.Count > 0 &&
                            conditions.All(c => c?.Name == "SStoryTrigger" || c?.Name == "SFinishMission" ||
                                c?.Name == "SFinishMissionAny");
                        var state = sourceCurrent || savedObjectives
                            ? NativeQuestPresentation.CheckConditions(Decode(source, conditions, "entry_", live: true))
                            : QuestRequirementTruth.Unknown;
                        inbound.Add(new NativeQuestCondition(new QuestRequirement("entry_" + inbound.Count, label,
                            QuestRequirementKind.Branch, source.QuestKey), state, true));
                    }
                    foreach (var previous in routes.Where(r => r.Step.FactionId == route.Step.FactionId && r != route))
                    {
                        bool precedes = previous.Index + 1 == route.Index;
                        if (precedes)
                            AddArrival(previous, WinAction(previous), success: true);
                        string redirect = previous.Step.NextStepOnFail;
                        if (redirect != route.Step.Id && (!precedes || !string.IsNullOrEmpty(redirect))) continue;
                        string failure = FailureAction(previous, instant: false);
                        if (failure.Length > 0)
                            AddArrival(previous, "Failure in " + RouteName(previous) + " • " + failure, success: false);
                        string instant = FailureAction(previous, instant: true);
                        if (instant.Length > 0)
                            AddArrival(previous, "Skipped " + RouteName(previous) + " • " + instant, success: false, instant: true);
                    }
                    NativeQuestConditionGroups.Pack(inbound, entryGroups, entryTruth);
                    bool enabled = faction != null && factions.IsEnabledFaction(faction);
                    int currentIndex = Array.FindIndex(chain, step => step.Id == faction?.QuestlineId);
                    var entryStatus = !enabled ? QuestDisplayStatus.Blocked :
                        active ? QuestDisplayStatus.Active :
                        alternative ? QuestDisplayStatus.AlternateNotSelected :
                        currentIndex < route.Index ? QuestDisplayStatus.Locked : QuestDisplayStatus.Unknown;
                    string entryReason = !enabled ? QuestFactionName(route.Step.FactionId) + " is inactive in this campaign." :
                        alternative ? "The faction drew a different option for this stage." :
                        currentIndex > route.Index ? "The faction has moved past this stage." : "";
                    string activation = route.Index == 0
                        ? "Starts on the first quest update after the faction becomes active."
                        : inbound.Count > 0 ? "Starts automatically when one of the conditions below is reached." :
                            "Starts automatically as the faction questline advances.";
                    if (byStep[route.Step.Id].Skip(1).Any())
                        activation += " The game randomly selects one option for this stage.";
                    string campaign = QuestFactionName(route.Step.FactionId) + " · Quests";
                    string name = NativeStrategyName(route.Strategy);
                    var completionGroups = new List<QuestRequirementGroup>();
                    var completionTruth = new Dictionary<string, QuestRequirementTruth>(StringComparer.Ordinal);

                    var win = Decode(route, route.Strategy.WinConditions, "win_", live: true);
                    foreach (var condition in win)
                        if (!string.IsNullOrEmpty(condition.Requirement.RelatedQuestKey))
                            route.CompletionLinks.Add(condition.Requirement.RelatedQuestKey);
                    NativeQuestConditionGroups.Pack(win.Where(x => x.Requirement.RelatedQuestKey != route.QuestKey),
                        completionGroups, completionTruth);
                    var following = route.Index + 1 < chain.Length ? chain[route.Index + 1] : route.Step;
                    var failedStep = string.IsNullOrEmpty(route.Step.NextStepOnFail)
                        ? following : Data.FactionQuestlines.GetRecord(route.Step.NextStepOnFail);
                    string failureAction = FailureAction(route, instant: false);
                    string instantAction = FailureAction(route, instant: true);
                    var outcomes = new List<string>();
                    if (failureAction.Length > 0)
                        outcomes.Add("Failure • " + failureAction + ". Then " + Destination(route, failedStep) + ".");
                    if (instantAction.Length > 0)
                        outcomes.Add("Skipped on entry • " + instantAction + ". Then " + Destination(route, failedStep) + ".");
                    var onSuccess = (route.Strategy.RunMissionsOnSuccess ?? new List<string>())
                        .Where(id => !string.IsNullOrEmpty(id)).Select(QuestStoryName).ToArray();
                    if (onSuccess.Length > 0)
                        outcomes.Add("Completing this stage puts " + string.Join(", ", onSuccess) + " on the mission map.");
                    if (following != route.Step && route.Strategy.WinConditions?.Any(c => c?.Name == "BEndless") != true)
                    {
                        var nextOptions = byStep[following.Id].ToArray();
                        string next = "After success • " + NextStage(following) + ".";
                        if (QuestPcpuRecipient(route.Strategy) != null && route.Index + 2 < chain.Length &&
                            nextOptions.Length == 1 && nextOptions[0].Strategy.WinConditions?.Any(c => c?.Name == "IAwaitingDays") == true)
                            next = QuestFactionName(route.Step.FactionId) + " confirms receipt. Wait one in-game day for " +
                                NextStage(chain[route.Index + 2]) + ".";
                        else if (nextOptions.Length == 1 && nextOptions[0].RepresentativeStory == null &&
                            nextOptions[0].Strategy.WinConditions?.Count > 0)
                            next += " " + WinAction(nextOptions[0]) + ".";
                        outcomes.Add(next);
                    }
                    string outcome = string.Join("\n", outcomes);
                    string details = QuestStrategyHints(route.Strategy);
                    var onStart = (route.Strategy.RunMissionsOnStart ?? new List<string>())
                        .Where(id => !string.IsNullOrEmpty(id) && id != route.RepresentativeStory).Select(QuestStoryName).ToArray();
                    if (onStart.Length > 0)
                        activation += " This puts " + string.Join(", ", onStart) + " on the mission map.";
                    // Do not infer completion from later quest position: failure and
                    // native jumps may also advance. Story completion is authoritative.
                    foreach (var pair in completionTruth) entryTruth[pair.Key] = pair.Value;
                    if (route.RepresentativeStory != null)
                    {
                        var info = new KnownQuest { Campaign = campaign, Order = route.Index * 4 + 2,
                            Issuer = QuestFactionName(route.Step.FactionId), Details = details,
                            Status = entryStatus, Reason = entryReason, Activation = activation, Outcome = outcome };
                        info.Groups.AddRange(entryGroups);
                        info.CompletionGroups.AddRange(completionGroups);
                        foreach (var pair in entryTruth) info.Truth[pair.Key] = pair.Value;
                        known[route.RepresentativeStory] = info;
                    }
                    else
                    {
                        string objective = win.Count == 0 ? "This stage advances automatically." : "";
                        result.Add(new QuestTrackerEntry(route.QuestKey, "native",
                            new QuestDefinition("quest", name, factionId: route.Step.FactionId, campaign: campaign,
                                issuer: QuestFactionName(route.Step.FactionId), objective: objective,
                                details: details, rewards: QuestStrategyRewards(route.Strategy), order: route.Index * 4 + 3, requirements: entryGroups),
                            new QuestState("quest", entryStatus, entryReason, entryTruth), completionGroups,
                            nativeActivation: true, activation: activation, outcome: outcome,
                            rewardPools: QuestStrategyRewardPools(route.Strategy),
                            requiredItems: QuestStrategyRequiredItems(route.Strategy),
                            rewardItems: QuestStrategyRewardItems(route.Strategy),
                            poolItems: QuestStrategyPoolItems(route.Strategy)));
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
                    Activation = "The game puts this mission on the map once the requirements below are met."
                };
                var links = pair.Value.GroupBy(x => (x.Route.QuestKey, x.Success))
                    .Select(g => g.First()).Select((link, index) => new NativeQuestCondition(
                        new QuestRequirement("launch_" + index, link.Success
                            ? WinAction(link.Route)
                            : "Reach " + RouteName(link.Route) + " in the " + QuestFactionName(link.Route.Step.FactionId) + " questline",
                            QuestRequirementKind.Branch, NativeQuestPresentation.LaunchEdge(link.Route.QuestKey,
                                QuestTrackerApi.NativeKey(pair.Key), link.Success, link.Route.CompletionLinks)),
                        QuestRequirementTruth.Unknown, true));
                NativeQuestConditionGroups.Pack(links, info.Groups, info.Truth);
                known[pair.Key] = info;
            }
            return result.AsReadOnly();
        }

        private static IReadOnlyList<QuestTrackerItem> QuestStrategyRequiredItems(FactionStrategyRecord strategy)
        {
            var conditions = strategy.WinConditions ?? new List<PerkParameter>();
            var items = new List<QuestTrackerItem>();
            if (QuestPcpuRecipient(strategy) != null)
                items.Add(new QuestTrackerItem(Data.StoryVars.TutorialAncomQuestItemId, "Sell or exchange at the recipient's station"));
            if (conditions.Any(c => c?.Name == "SStoryTrigger" && c.StrVal == CovertOpsEspionage))
                items.Add(new QuestTrackerItem("quest_hacked_pcpu", "Recover and evacuate with it"));
            var itemCount = conditions.FirstOrDefault(c => c?.Name == "IReceiveItemCount");
            foreach (var c in conditions.Where(c => c != null && !string.IsNullOrEmpty(c.StrVal)))
                if (c.Name == "SPlayerHasItem" || c.Name == "SReceiveItem")
                    items.Add(new QuestTrackerItem(c.StrVal, (c.Name == "SPlayerHasItem" ? "Carry " : "Deliver ") +
                        (itemCount?.IntVal.ToString(CultureInfo.InvariantCulture) ?? "1")));
            return items;
        }

        private static string QuestHours(double hours) => hours >= 24 && hours % 24 == 0
            ? (hours / 24).ToString(CultureInfo.InvariantCulture) + (hours == 24 ? " day" : " days")
            : hours.ToString(CultureInfo.InvariantCulture) + (hours == 1 ? " hour" : " hours");
    }
}
