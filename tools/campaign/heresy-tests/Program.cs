using System;
using System.Collections.Generic;
using System.Linq;
using ImperiumOfMan;

var flags = new HashSet<string>();
bool Passed(string id) => flags.Contains(id);
void Require(bool result, string description) { if (!result) throw new Exception(description); }
Require(HeresyCampaign.Missions.Count == 10, "Ten missions");
Require(HeresyCampaign.Missions.Select(m => m.CombatDeckCount).SequenceEqual(new[] { 3, 3, 4, 4, 5, 5, 6, 6, 7, 7 }),
    "Authored combat deck escalation independent of equipment and native difficulty");
Require(HeresyCampaign.Missions.All(m => m.CombatDeckCount >= 3 && m.CombatDeckCount <= 7), "Three through seven combat decks");
Require(HeresyCampaign.Missions.Select(m => m.Station).Distinct().Count() == 10, "Distinct stations");
Require(HeresyCampaign.Missions.Select(m => m.IssuerLabel).Distinct().Count() == 10, "Distinct issuers");
Require(HeresyCampaign.Missions.Select(m => m.MaximumTier).SequenceEqual(Enumerable.Range(2, 10)), "Explicit escalating tiers");
Require(HeresyCampaign.Missions[0].MinimumTier == 1 && HeresyCampaign.Missions[9].Station == "iomTitan", "PDF through Titan");
Require(HeresyCampaign.Missions[0].EnemyTier("stage1") == 1 && HeresyCampaign.Missions[0].EnemyTier("stage2") == 2, "PDF then Cadians");
Require(HeresyCampaign.Missions.Skip(1).All(m => m.EnemyTier("stage1") == m.MaximumTier), "Specialist tiers fixed");
Require(HeresyCampaign.Missions.All(m => m.Encounter.MissionDifficulty == 5 && m.Encounter.ShownDifficulty == 11), "All missions endgame difficulty");
Require(HeresyCampaign.Missions[0].Encounter.HostilePoints >= 2400 && HeresyCampaign.Missions[0].Encounter.MinimumRoster >= 80, "Opening massed Guard assault");
Require(HeresyCampaign.Missions[0].Encounter.MinimumRoster > HeresyCampaign.Missions[9].Encounter.MinimumRoster, "Guard hordes vs elite garrisons");
foreach (var m in HeresyCampaign.Missions)
{
    var e = m.Encounter;
    Require(e.HostilePoints >= 2400 && e.ItemPoints >= 900 && e.MinimumRoster > 0 && e.MaximumRoster >= e.MinimumRoster, "Independent per-quest budget");
    Require(e.RosterTarget(1f) == e.MinimumRoster && e.RosterTarget(.5f) < e.MinimumRoster && e.RosterTarget(10f) <= e.MaximumRoster, "Bounded difficulty scaling");
    Require(!e.CanAddReserve(e.MaximumRoster, 1, e.MaximumRoster), "Reserve cap");
    Require(!e.CanAddReserve(e.MinimumRoster, 1, e.MinimumRoster), "No additions when target met");
    Require(e.CanAddReserve(e.MinimumRoster - 1, 1, e.MinimumRoster), "Whole squad top-up");
}
var fixtureFlags = new HashSet<string> { HeresyCampaign.FixturePrerequisite };
Require(HeresyCampaign.CanDeclare(HeresyCampaign.EligibleTriggers(fixtureFlags.Contains, true)) &&
    !fixtureFlags.Contains(HeresyCampaign.Prerequisite), "Fixture prerequisite does not impersonate Inner Writ completion");
Require(!HeresyCampaign.CanDeclare(HeresyCampaign.EligibleTriggers(fixtureFlags.Contains, false)), "Normal campaign ignores fixture prerequisite");
fixtureFlags.Add(HeresyCampaign.Declaration);
Require(HeresyCampaign.Next(HeresyCampaign.EligibleTriggers(fixtureFlags.Contains, false)) == null &&
    !HeresyCampaign.BlocksOrdinaryImperialContracts(HeresyCampaign.EligibleTriggers(fixtureFlags.Contains, false)),
    "Stale fixture cannot offer quests or suspend Imperial access in a normal game");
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
for (int count = 1; count <= 7; count++)
{
    var service = Enumerable.Range(1, count).Where(i => ImperialFieldFacilities.ForDeck(i, count) != ImperialFacilityKind.None).ToArray();
    Require(ImperialFieldFacilities.ForDeck(1, count) == ImperialFacilityKind.None &&
        ImperialFieldFacilities.ForDeck(count, count) == ImperialFacilityKind.None, "No entry or final objective facilities");
    Require(service.Length == Math.Max(0, (count - 1) / 2), "Even interior service decks");
    Require(service.All(i => (ImperialFieldFacilities.ForDeck(i, count) &
        (ImperialFacilityKind.Workshop | ImperialFacilityKind.Galley)) ==
        (ImperialFacilityKind.Workshop | ImperialFacilityKind.Galley)), "Workshops and galleys paired");
    Require(service.Count(i => (ImperialFieldFacilities.ForDeck(i, count) & ImperialFacilityKind.Processing) != 0) ==
        (count >= 3 ? 1 : 0), "One specialized processing deck");
}
Require(ImperialFieldFacilities.StageNumber("arrival") == -1 && ImperialFieldFacilities.StageNumber("stage7") == 7, "Combat deck ordinals");
Console.WriteLine("Heresy campaign progression checks passed.");
