using System;
using System.Collections.Generic;
using System.Linq;
using ImperiumOfMan.QuestTracking;

void Require(bool value, string message) { if (!value) throw new Exception(message); }
void Reject(Action action, string description)
{
    bool rejected = false;
    try { action(); } catch (ArgumentException) { rejected = true; }
    Require(rejected, description);
}

Require(QuestTrackerApi.EnabledByDefault && QuestTrackerApi.SettingKey == "interface.quest_tracker", "Enabled by default");
var a = new QuestDefinition("one", "First mission", factionId: "faction_a", nativeStoryId: "intro");
var group = new QuestRequirementGroup(QuestRequirementMode.Any,
    new QuestRequirement("first", "First route", QuestRequirementKind.QuestCompletion, QuestTrackerApi.NativeKey("intro")),
    new QuestRequirement("second", "Alternate route", QuestRequirementKind.QuestCompletion, QuestTrackerApi.CustomKey("test.other", "alt")));
var b = new QuestDefinition("two", "Second mission", requirements: new[] { group });
QuestTrackerApi.PublishDefinitions("test.provider", new[] { a, b });
Require(QuestTrackerApi.ReadSnapshot().Count == 2, "Registered display records");
Require(QuestTrackerApi.ReadSnapshot().All(x => x.State.Status == QuestDisplayStatus.Unknown), "Unknown until state published");
Require(!QuestTrackerApi.PublishStates("test.provider", 0, Array.Empty<QuestState>()), "No active campaign");
QuestTrackerApi.BeginCampaign();
long generation = QuestTrackerApi.CampaignGeneration;
var conditions = new Dictionary<string, QuestRequirementTruth> { ["first"] = QuestRequirementTruth.Met };
var state = new QuestState("two", QuestDisplayStatus.Eligible, "Waiting for offer", conditions);
conditions["first"] = QuestRequirementTruth.Unmet;
Require(QuestTrackerApi.PublishStates("test.provider", generation, new[] { state }), "Valid state");
var row = QuestTrackerApi.ReadSnapshot().Single(x => x.Definition.Id == "two");
Require(row.State.Truth("first") == QuestRequirementTruth.Met && row.State.Truth("second") == QuestRequirementTruth.Unknown, "Immutable state and unknown default");
Require(row.Definition.RequirementGroups[0].Mode == QuestRequirementMode.Any, "OR retained");
Reject(() => QuestTrackerApi.PublishDefinitions("test.other", new[] { new QuestDefinition("alias", "Duplicate", nativeStoryId: "intro") }), "Duplicate native augmentation rejected");
Reject(() => QuestTrackerApi.PublishStates("test.provider", generation, new[] { new QuestState("missing", QuestDisplayStatus.Available) }), "Unregistered state rejected");
Reject(() => QuestTrackerApi.PublishDefinitions("native", new[] { a }), "Reserved provider namespace");
QuestTrackerApi.BeginCampaign();
Require(!QuestTrackerApi.PublishStates("test.provider", generation, new[] { state }), "Stale campaign generation rejected");
Require(QuestTrackerApi.ReadSnapshot().All(x => x.State.Status == QuestDisplayStatus.Unknown), "No cross-save state leakage");
Require(QuestTrackerApi.ReadSnapshot().Count == 2, "Definitions survive new campaign");
QuestTrackerApi.RemoveProvider("test.provider");
Require(QuestTrackerApi.ReadSnapshot().Count == 0, "Provider removal");
var rows = new[]
{
    new NativeQuestCondition(new QuestRequirement("mandatory", "Required standing"), QuestRequirementTruth.Met),
    new NativeQuestCondition(new QuestRequirement("option_a", "Route A"), QuestRequirementTruth.Unmet, true),
    new NativeQuestCondition(new QuestRequirement("option_b", "Route B"), QuestRequirementTruth.Met, true)
};
var groups = new List<QuestRequirementGroup>();
var truth = new Dictionary<string, QuestRequirementTruth>();
NativeQuestConditionGroups.Pack(rows, groups, truth);
Require(groups.Count == 2 && groups[0].Mode == QuestRequirementMode.All && groups[1].Mode == QuestRequirementMode.Any,
    "Native AND with one OR group");
Require(groups[1].Requirements.Count == 2 && truth["option_b"] == QuestRequirementTruth.Met, "Native alternatives retained");
Require(NativeQuestPresentation.DescribeConditions(rows, "") == "Required standing and (Route A or Route B)",
    "Activation text preserves both the required action and the choice");
Require(NativeQuestPresentation.CheckConditions(rows) == QuestRequirementTruth.Met,
    "One completed alternative and all mandatory conditions make progress possible");
Require(NativeQuestPresentation.CheckConditions(rows.Take(2)) == QuestRequirementTruth.Unmet,
    "An unmet alternative does not activate the next stage");
Require(NativeQuestPresentation.CheckConditions(new[]
{
    rows[1],
    new NativeQuestCondition(rows[2].Requirement, QuestRequirementTruth.Unknown, true)
}) == QuestRequirementTruth.Unknown, "Unrecorded branch progress stays unknown");
Require(QuestTrackerApi.NativeStrategyKey("step", "strategy", false) != QuestTrackerApi.NativeStrategyKey("step", "strategy", true),
    "Entry and resolution keys differ");
Require(QuestTrackerApi.NativeStrategyKey("ab", "c", false) != QuestTrackerApi.NativeStrategyKey("a", "bc", false),
    "Strategy identity is unambiguous");
Reject(() => QuestTrackerApi.PublishDefinitions("native-strategy", new[] { a }), "Reserved native strategy namespace");
Require(NativeQuestPresentation.SingleMission(new[] { ("SFinishMission", "intro") }, new[] { "intro" }) == "intro",
    "Mission-only quest merges into story card");
Require(NativeQuestPresentation.SingleMission(new[] { ("SFinishMission", "intro"), ("IReputation", "") }, new[] { "intro" }) == null,
    "Compound quest retains its own card");
Require(NativeQuestPresentation.SingleMission(new[] { ("SFinishMissionAny", "a"), ("SFinishMissionAny", "b") }, Array.Empty<string>()) == null,
    "Alternative missions retain one compound quest");
Require(NativeQuestPresentation.SingleMission(new[] { ("SFinishMission", "a") }, new[] { "b" }) == null,
    "Distinct entry mission prevents merging");
Require(NativeQuestPresentation.LaunchEdge("q", "q", true, Array.Empty<string>()) == null, "No self-edge");
Require(NativeQuestPresentation.LaunchEdge("q", "m", false, new[] { "m" }) == null, "No false reciprocal entry/completion edge");
Require(NativeQuestPresentation.LaunchEdge("q", "m", true, Array.Empty<string>()) == "q", "Success launch edge retained");
Require(QuestTrackerApi.NativeQuestKey("step", "phase") == QuestTrackerApi.NativeStrategyKey("step", "phase", true),
    "Stable native quest key");
Console.WriteLine("Quest tracker API checks passed.");
