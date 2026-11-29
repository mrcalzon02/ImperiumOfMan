using System;
using System.Collections.Generic;
using System.Linq;
using ImperiumOfMan;

var flags = new HashSet<string>();
bool Passed(string id) => flags.Contains(id);
void Require(bool result, string description) { if (!result) throw new Exception(description); }
Require(HeresyCampaign.Missions.Count == 10, "Ten missions");
Require(HeresyCampaign.Missions.Select(m => m.Station).Distinct().Count() == 10, "Distinct stations");
Require(HeresyCampaign.Missions.Select(m => m.IssuerLabel).Distinct().Count() == 10, "Distinct issuers");
Require(HeresyCampaign.Missions.Select(m => m.MaximumTier).SequenceEqual(Enumerable.Range(2, 10)), "Explicit escalating tiers");
Require(HeresyCampaign.Missions[0].MinimumTier == 1 && HeresyCampaign.Missions[9].Station == "iomTitan", "PDF through Titan");
Require(HeresyCampaign.Missions[0].EnemyTier("stage1") == 1 && HeresyCampaign.Missions[0].EnemyTier("stage2") == 2, "PDF then Cadians");
Require(HeresyCampaign.Missions.Skip(1).All(m => m.EnemyTier("stage1") == m.MaximumTier), "Specialist tiers fixed");
var fixtureFlags = new HashSet<string> { HeresyCampaign.FixturePrerequisite };
Require(HeresyCampaign.CanDeclare(fixtureFlags.Contains) && !fixtureFlags.Contains(HeresyCampaign.Prerequisite), "Fixture prerequisite does not impersonate Inner Writ completion");
Require(HeresyCampaign.Next(Passed) == null && !HeresyCampaign.CanDeclare(Passed), "No early activation");
flags.Add(HeresyCampaign.Prerequisite);
Require(HeresyCampaign.CanDeclare(Passed), "Existing campaign completion unlocks declaration");
flags.Add(HeresyCampaign.Declaration);
Require(HeresyCampaign.BlocksOrdinaryImperialContracts(Passed), "Ordinary contracts suspended");
Require(!HeresyCampaign.CanLaunch(HeresyCampaign.Missions[1].Id, Passed), "No skipping");
for (int i = 0; i < 10; i++)
{
    var mission = HeresyCampaign.Missions[i];
    Require(HeresyCampaign.Next(Passed) == mission, "Expected mission");
    Require(mission.Matchup == "Magnum vs Imperium", "Player matchup");
    Require(!HeresyCampaign.CanRecordEvidence(mission.Id, true, true, false, Passed), "Failed extraction");
    Require(!HeresyCampaign.CanRecordEvidence(mission.Id, true, false, true, Passed), "Missing evidence");
    Require(!HeresyCampaign.CanRecordEvidence(mission.Id, false, true, true, Passed), "Missing objective");
    Require(HeresyCampaign.CanRecordEvidence(mission.Id, true, true, true, Passed), "Successful extraction");
    flags.Add(mission.EvidenceTrigger);
    Require(!HeresyCampaign.CanLaunch(mission.Id, Passed), "No replay award");
    Require(HeresyCampaign.CanCountermand(Passed) == (i == 9), "No premature countermand");
}
flags.Add(HeresyCampaign.Countermand);
Require(HeresyCampaign.Status(Passed) == HeresyStatus.Countermanded, "Reinstatement");
Require(!HeresyCampaign.BlocksOrdinaryImperialContracts(Passed) && HeresyCampaign.Next(Passed) == null, "Ordinary contracts resumed");
Require(!HeresyCampaign.ClaimsStation && !HeresyCampaign.ChangesImperialReputation, "No world mutation");
Console.WriteLine("Heresy campaign progression checks passed.");
