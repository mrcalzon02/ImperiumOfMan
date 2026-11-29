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
Console.WriteLine("Quest tracker API checks passed.");
