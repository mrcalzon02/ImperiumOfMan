using System;
using System.Collections.Generic;

namespace ImperiumOfMan
{
    // Data and progression rules for the normal campaign and the isolated test fixture.
    internal enum HeresyObjective { Recover, Sabotage, Escort, Hunt }
    internal enum HeresyStatus { Unavailable, DeclaredHeretical, Countermanded }

    internal sealed class HeresyMission
    {
        internal readonly int Number, MinimumTier, MaximumTier;
        internal readonly string Key, Title, Station, Body, Issuer, Office, Target, Evidence, TemplateStation;
        internal readonly string EntryDeck, MiddleDeck, FinalDeck, Briefing, Task, Report;
        internal readonly HeresyObjective Objective;

        internal HeresyMission(int number, int minimumTier, int maximumTier, string key,
            string title, string station, string body, string issuer, string office,
            HeresyObjective objective, string target, string evidence, string entryDeck,
            string middleDeck, string finalDeck, string briefing, string task, string report, string templateStation = null)
        {
            Number = number; MinimumTier = minimumTier; MaximumTier = maximumTier;
            Key = key; Title = title; Station = station; Body = body; Issuer = issuer; Office = office;
            Objective = objective; Target = target; Evidence = evidence;
            EntryDeck = entryDeck; MiddleDeck = middleDeck; FinalDeck = finalDeck;
            Briefing = briefing; Task = task; Report = report;
            TemplateStation = templateStation;
        }

        internal string Id => HeresyCampaign.PlayerIdentity + "_quest_" + Key;
        internal string EvidenceTrigger => Id + "_evidence_verified";
        internal string IssuerLabel => Issuer + " — " + Office;
        internal string Matchup => "Magnum vs Imperium";
        internal HeresyEncounter Encounter => HeresyCampaign.EncounterFor(Number);
        internal int CombatDeckCount => HeresyCampaign.CombatDecksFor(Number);

        // Mission 21 deliberately opens with PDF troops before Cadian reinforcements.
        internal int EnemyTier(string stage) => MinimumTier < MaximumTier && stage == "stage1"
            ? MinimumTier : MaximumTier;
    }

    // Endgame encounter pressure is a separately authored axis. None of these
    // numbers is derived from the enemy equipment tier or live faction tech.
    internal sealed class HeresyEncounter
    {
        internal readonly int HostilePoints, ItemPoints, MinimumRoster, MaximumRoster;
        internal readonly string ForceName;
        internal int MissionDifficulty => 5;
        // Native story rating: show the same endgame rating independently of equipment.
        internal int ShownDifficulty => 11;

        internal HeresyEncounter(int hostilePoints, int itemPoints, int minimumRoster, int maximumRoster, string forceName)
        {
            HostilePoints = hostilePoints; ItemPoints = itemPoints;
            MinimumRoster = minimumRoster; MaximumRoster = maximumRoster; ForceName = forceName;
        }

        internal int RosterTarget(float monsterScale)
        {
            // Respect lower difficulty settings; bound supplemental groups on the
            // higher settings without rewriting the game's original roster.
            return Math.Min(MaximumRoster, Math.Max(0, (int)Math.Round(MinimumRoster *
                Math.Max(0f, monsterScale), MidpointRounding.AwayFromZero)));
        }

        internal bool CanAddReserve(int current, int members, int target) =>
            members > 0 && current < target && current + members <= MaximumRoster;
    }

    internal static class HeresyCampaign
    {
        // Presentation identity, NOT an autonomous simulated faction record.
        internal const string PlayerIdentity = "iom_magnum";
        internal const string OpponentIdentity = "iom_faction";
        internal const string PlayerName = "Magnum";
        internal const string OpponentName = "Imperium";
        internal const string EmblemAsset = "Art/Magnum/magnum_faction_icon.png";
        internal const string Prerequisite = "iom_faction_campaign_complete";
        internal const string Declaration = "iom_magnum_heresy_declared";
        internal const string FixturePrerequisite = "iom_magnum_heresy_disposable_fixture";
        internal const string Countermand = "iom_magnum_heresy_countermanded";
        internal const string ChaplainRole = "iom_heresy_chaplain";
        internal const string CampaignName = "The Writ of Heresy";

        // Initial calibration per combat deck at the normal monster-point setting.
        // The first encounter deliberately has the highest infantry headcount.
        // Native placement may still reject squads where there is no valid room.
        private static readonly HeresyEncounter[] Encounters =
        {
            new(2400, 900, 88, 120, "Massed PDF and Cadian Guardsmen"),
            new(2600, 960, 76, 112, "Arbites, Valhallans and Steel Legion"),
            new(2700, 980, 72, 104, "Elysian assault formations"),
            new(2800, 1000, 68, 100, "Krieg siege formations"),
            new(2900, 1020, 64, 96, "Tempestus Scions"),
            new(3000, 1040, 60, 92, "Skitarii detachments"),
            new(3100, 1060, 56, 88, "Sisters of Battle"),
            new(3200, 1080, 52, 84, "Ordo Xenos formations"),
            new(3300, 1100, 48, 80, "Grey Knights and supporting guards"),
            new(3500, 1200, 44, 76, "Golden Paladins and the Chaplain")
        };

        // Authored combat decks, independent of native random difficulty stage counts.
        // A native arrival shuttle, where present, is not a combat deck.
        private static readonly int[] CombatDeckCounts = { 3, 3, 4, 4, 5, 5, 6, 6, 7, 7 };

        internal static int CombatDecksFor(int missionNumber)
        {
            int index = missionNumber - 21;
            if (index < 0 || index >= CombatDeckCounts.Length) throw new ArgumentOutOfRangeException(nameof(missionNumber));
            return CombatDeckCounts[index];
        }

        // A disposable fixture flag must never substitute for genuine completion in a normal game.
        internal static Func<string, bool> EligibleTriggers(Func<string, bool> passed, bool fixtureMode) =>
            id => (id != FixturePrerequisite || fixtureMode) && passed(id);

        internal static HeresyEncounter EncounterFor(int missionNumber)
        {
            int index = missionNumber - 21;
            if (index < 0 || index >= Encounters.Length) throw new ArgumentOutOfRangeException(nameof(missionNumber));
            return Encounters[index];
        }

        private static readonly HeresyMission[] Definitions =
        {
            new HeresyMission(21, 1, 2, "condemnation", "The Condemnation", "Gloria", "Mars", "Imperial Prefect", "Office of Compliance", HeresyObjective.Recover,
                "Execution Warrant", "Execution Warrant", "Hesperia Dispatch Yard", "Detention Galleries", "Warrant Registry",
                "By authority of the Imperial Prefecture, the company aboard the Magnum is declared heretical. Your commission is revoked. Submit to the officers dispatched to Hesperia's yard at Gloria Terminal. Resistance will be entered against your record.",
                "Recover the execution warrant and return to the Magnum.",
                "The warrant bears a judicial registration number. There is an appeal procedure, but the registry is on Terra. We are not surrendering this ship.", templateStation: "iomHesperiaFabrication"),
            new HeresyMission(22, 3, 3, "appeal_in_blood", "An Appeal in Blood", "iomTerra", "Earth", "Magistrate", "Office of Imperial Adjudication", HeresyObjective.Recover,
                "Original Judgment", "Original Judgment", "Outer Precinct", "Judicial Galleries", "Judgment Archive",
                "You have petitioned under the ancient right of appeal. The petition does not suspend your sentence. I can tell you where the judgment is lodged. I cannot order the Arbites to stand aside.",
                "Recover the original judgment and extract.",
                "The judgment cites an emergency ecclesiastical referral. Military Intelligence at Canaan Terminal, Phobos, holds the reports upon which it was founded."),
            new HeresyMission(23, 4, 4, "witness_of_arms", "The Witness of Arms", "Canaan", "Phobos", "Imperial Provost", "Office of Military Intelligence", HeresyObjective.Recover,
                "Reconnaissance Docket", "Reconnaissance Docket", "Munitions Dock", "Signal Galleries", "Reconnaissance Archive",
                "I have reviewed the index of the files attached to your condemnation. Observations of your operations were submitted without their full operational context. The original reports are in the restricted communications archive.",
                "Recover the original reconnaissance docket and extract.",
                "The reports document contact with hostile supernatural forces, not voluntary allegiance to them. The enforcement copies were circulated through Havoc.", templateStation: "iomPhobos"),
            new HeresyMission(24, 5, 5, "machinery_of_judgment", "The Machinery of Judgment", "iomHavoc", "Havoc", "Senior Legate", "Office of Security Enforcement", HeresyObjective.Sabotage,
                "serverStation", "Enforcement Routing Record", "Fabrication Docks", "Confiscation Galleries", "Authorization Server",
                "Your confiscation orders are being processed as a single enforcement package. Disable its authorization server. The office retains a mirrored routing record; your ship can obtain it when the lock is released.",
                "Disable the confiscation authorization server and extract. Preserve the mirrored routing record.",
                "The local confiscation queue is interrupted. The routing record names a logistics officer at Fuller whose testimony was omitted from the enforcement package."),
            new HeresyMission(25, 6, 6, "witness_condemned", "A Witness Condemned", "iomMoom", "Fuller", "Quartermaster-General", "Office of Imperial Logistics", HeresyObjective.Escort,
                "manager", "Sworn Logistics Testimony", "Provisioning Dock", "Detention Stores", "Evacuation Bunker",
                "The officer in custody witnessed your company executing legitimate requisition orders. I will not falsify the muster roll to protect you, but neither will I permit a sworn witness to vanish from it.",
                "Escort the detained witness to the extraction bunker and leave successfully.",
                "The witness has signed the testimony. Foundry Primaris maintains an independent machine record of the orders and their execution at Red Tiangong."),
            new HeresyMission(26, 7, 7, "machine_does_not_lie", "The Machine Does Not Lie", "RedTiangong", "Mars", "Magos Logis", "Office of Data Authentication", HeresyObjective.Recover,
                "Authenticated Operational Record", "Authenticated Operational Record", "Loading Levels", "Cogitator Galleries", "Verification Vault",
                "Organic testimony is vulnerable to error. The primary machine record is not in the enforcement archive. Retrieve it intact. Its authenticated sequence shall be compared with the submitted allegations.",
                "Recover the authenticated operational record and extract.",
                "Authentication complete. No deliberate alteration of the original operational reports is detected. The unresolved question is doctrinal, not computational. Proceed to the assessment at EStation.", templateStation: "iomFoundryPrimaris"),
            new HeresyMission(27, 8, 8, "measure_of_faith", "The Measure of Faith", "EStation", "Mechta", "Canoness", "Office of Doctrinal Purity", HeresyObjective.Recover,
                "Original Purity Assessment", "Original Purity Assessment", "Customs Precinct", "Censure Galleries", "Sealed Assessment Vault",
                "Do not mistake an opportunity for examination for absolution. The initial assessment was sealed when the emergency petition took precedence. Obtain it. Let the record speak before the Emperor.",
                "Recover the original purity assessment and extract.",
                "The original assessment records exposure and suspicion, not a definitive finding of corruption. The extraordinary referral is held at Caloris."),
            new HeresyMission(28, 9, 9, "unquestionable_seal", "The Unquestionable Seal", "CalorisPlanitia", "Mercury", "Inquisitorial Interrogator", "Office of Extraordinary Investigation", HeresyObjective.Recover,
                "Unredacted Referral", "Unredacted Referral", "Ore Transit", "Inquisitorial Annex", "Restricted Referral Office",
                "You have obtained enough documentation to challenge the jurisdiction of the ordinary offices. The referral was sealed at a higher level. I will not name the authority until you have its unredacted document.",
                "Recover the unredacted referral and extract.",
                "The original petition came from within the Grey Knights' command structure. The sealed naval transmission is held at Broadsword, in the Saturn system."),
            new HeresyMission(29, 10, 10, "silence_of_the_righteous", "The Silence of the Righteous", "iomBroadsword", "Titan orbit", "Imperial Naval Auditor", "Office of Strategic Command", HeresyObjective.Recover,
                "Command Cipher", "Command Cipher", "Naval Berth", "Garrison Galleries", "Command Vault",
                "The cipher identifies the officer responsible for originating the petition and permits a review by superior command. The garrison has been instructed that your company is a threat to Imperial security. Expect no cooperation.",
                "Recover the command cipher and extract.",
                "The cipher identifies a Chaplain at the Fortress of Titan. The accumulated dossier is sufficient to petition for review if his sealed deposition can be obtained. The fortress has mobilized its Golden Paladins."),
            new HeresyMission(30, 11, 11, "last_loyal_man", "The Last Loyal Man", "iomTitan", "Titan", "Lord Justiciar", "Office of Final Adjudication", HeresyObjective.Hunt,
                "iom_heresy_chaplain", "Chaplain's Sealed Deposition", "Fortress Approach", "Paladin Sanctums", "Chaplain's Sanctum",
                "The originating Chaplain refuses to withdraw the declaration. Your record indicates that his judgment is unsustainable. His personal deposition remains sealed within the fortress. Defeat his guard and the Chaplain, then return with the deposition for a final ruling.",
                "Eliminate the Chaplain, secure his sealed deposition, and extract. The declaration remains in effect until the dossier is reviewed.",
                "The declaration of heresy is countermanded. No evidence of corruption has been established against the deceased Chaplain. His deposition records a sincere conviction that your company had fallen to the enemy. He was, as you claimed yourselves to be, a loyal servant of the Imperium. Your commission is restored. The record of the dead will remain."),
        };
        internal static IReadOnlyList<HeresyMission> Missions { get; } = Array.AsReadOnly(Definitions);

        // All progress is contiguous, durable, and independent of faction reputation.
        // The game adapter supplies StoryTriggers.IsPassed and writes only after verified extraction.
        internal static int CompletedCount(Func<string, bool> passed)
        {
            int count = 0;
            foreach (var mission in Missions)
            {
                if (!passed(mission.EvidenceTrigger)) break;
                count++;
            }
            return count;
        }

        private static bool HasPrerequisite(Func<string, bool> passed) =>
            passed(Prerequisite) || passed(FixturePrerequisite);

        internal static HeresyStatus Status(Func<string, bool> passed)
        {
            if (!HasPrerequisite(passed) || !passed(Declaration)) return HeresyStatus.Unavailable;
            return CompletedCount(passed) == Missions.Count && passed(Countermand)
                ? HeresyStatus.Countermanded : HeresyStatus.DeclaredHeretical;
        }

        internal static bool CanDeclare(Func<string, bool> passed) =>
            HasPrerequisite(passed) && !passed(Declaration);

        internal static HeresyMission Next(Func<string, bool> passed)
        {
            if (Status(passed) != HeresyStatus.DeclaredHeretical) return null;
            int completed = CompletedCount(passed);
            return completed < Missions.Count ? Missions[completed] : null;
        }

        internal static bool CanLaunch(string missionId, Func<string, bool> passed) =>
            string.Equals(Next(passed)?.Id, missionId, StringComparison.Ordinal) && missionId != null;

        // A failed raid, an incomplete objective, or extraction with missing evidence never advances.
        internal static bool CanRecordEvidence(string missionId, bool objectiveMet, bool evidenceSecured,
            bool extractedSuccessfully, Func<string, bool> passed) =>
            objectiveMet && evidenceSecured && extractedSuccessfully && CanLaunch(missionId, passed);

        internal static bool CanCountermand(Func<string, bool> passed) =>
            Status(passed) == HeresyStatus.DeclaredHeretical && CompletedCount(passed) == Missions.Count;

        internal static bool BlocksOrdinaryImperialContracts(Func<string, bool> passed) =>
            Status(passed) == HeresyStatus.DeclaredHeretical;

        // Never claim a station, alter faction relations, or award ordinary faction reputation for this arc.
        internal static bool ClaimsStation => false;
        internal static bool ChangesImperialReputation => false;
    }
}
