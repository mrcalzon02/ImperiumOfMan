using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;
using MGSC;
using ImperiumOfMan.QuestTracking;

namespace ImperiumOfMan
{
    public static partial class Plugin
    {
        private static string DescribeNativeStoryLaunch(SpaceGameMode game, KnownQuest info, StoryMissionRecord record, Mission mission)
        {
            var triggers = game.Get<StoryTriggers>();
            var missions = game.Get<Missions>();
            var stations = game.Get<Stations>();
            var factions = game.Get<Factions>();
            var mercenaries = game.Get<Mercenaries>();
            string stationName = QuestStationName(mission?.StationId ?? record.StationId);
            string launchBlock = null;
            bool finished = triggers.FinishedStoryMissions.Contains(record.Id);

            void SetWaiting(bool ready, string message)
            {
                if (mission != null || finished) return;
                info.Status = ready ? QuestDisplayStatus.Eligible : QuestDisplayStatus.Locked;
                info.Reason = message;
            }

            void ScriptedOffer(string story, string action)
            {
                string title = QuestStoryName(story);
                info.Activation = "Complete " + title + ". " + action;
                SetWaiting(false, triggers.FinishedStoryMissions.Contains(story)
                    ? title + " is complete. There is no current offer at " + stationName + "."
                    : "Complete " + title + " to advance to this operation.");
            }

            void EarthCaptureOffer(string factionId, string stepId, string story = null)
            {
                string factionName = QuestFactionName(factionId);
                string previousMission = story == null ? "" : "Complete " + QuestStoryName(story) + ". Then ";
                int current = stations.Values.Count(s => s.SpaceObjectId == "earth" && s.OwnerFactionId == factionId);
                info.Activation = previousMission + (story == null ? "Help " : "help ") + factionName +
                    " gain control of at least one Earth station. When its Earth-capture phase resolves, the faction's broadcast creates this operation at " +
                    stationName + ".";
                if (mission == null && !finished && factions.Get(factionId, logMissing: false)?.QuestlineId == stepId)
                {
                    info.Activation = JoinQuestDetails(info.Activation, factionName + " currently holds " + current + " Earth stations.");
                    SetWaiting(current > 0, current > 0 ? "Return to the space HUD for the Earth-capture broadcast."
                        : "Help " + factionName + " take control of an Earth station.");
                }
            }

            switch (record.Id)
            {
                // The opening space scenario creates both tutorial missions before the defense launches.
                case "tutorial_1_defense":
                    info.Activation = "Start a new campaign and continue the tutorial when prompted. The defense launches automatically aboard the Magnum.";
                    if (triggers.IsPassed("Finish_Tutorial") && !finished)
                    {
                        info.Status = QuestDisplayStatus.AlternateNotSelected;
                        info.Reason = "The opening tutorial was skipped.";
                    }
                    break;
                case "tutorial_2_revenge":
                    info.Activation = "Continue the opening tutorial and finish defending the Magnum. After the defense, open " + stationName +
                        " and start the highlighted operation.";
                    info.Outcome = "Success rewards the PCPU, called " + QuestItemName(Data.StoryVars.TutorialAncomQuestItemId) +
                        " in your inventory. Skipping the tutorial puts it directly in Magnum cargo.";
                    if (triggers.IsPassed("Finish_Tutorial") && !finished)
                    {
                        info.Status = QuestDisplayStatus.AlternateNotSelected;
                        info.Reason = "The opening tutorial was skipped. It granted the PCPU directly.";
                    }
                    else
                        SetWaiting(false, "Finish defending the Magnum, then select " + stationName + ".");
                    break;
                // StorySystem.CanVisitStation and SpawnPeaceVisitMission are the actual entry point.
                case "xio_1_sinkhole":
                    bool contacted = triggers.IsPassed("ksiomara_orbit_1");
                    bool received = triggers.IsPassed("ksiomara_gift_received");
                    bool activated = triggers.IsPassed("ksiomara_gift_activated");
                    float standing = factions.Get("RealWare", logMissing: false)?.PlayerReputation ?? 0f;
                    string skull = QuestItemName("quest_skull_xiomara");
                    info.Activation = "Finish or skip the tutorial, then enter Venus orbit with negative Tezctlan reputation to hear Xiomara. " +
                        "On a regular Venus mission, let Quasimorphosis reach the Baron phase so Xiomara can appear. " +
                        "Complete or evacuate the raid to receive the " + skull + " in Magnum cargo. Apply the skull to a clone. " +
                        "Reach +75 reputation with RealWare, then select " + stationName + " and launch a regular station visit. The raid starts from that visit.\n" +
                        "RealWare reputation now " + standing.ToString("0.##", CultureInfo.InvariantCulture) + " / +75.";
                    if (!contacted)
                        SetWaiting(false, "Finish the tutorial and enter Venus orbit with negative Tezctlan reputation.");
                    else if (!received)
                        SetWaiting(false, "Reach a Baron spawn on a regular Venus raid, then complete or evacuate the raid.");
                    else if (!activated)
                        SetWaiting(false, "Apply the " + skull + " to a clone.");
                    else if (standing < 75f)
                        SetWaiting(false, "Raise RealWare reputation to +75 to enter " + stationName + ".");
                    else if (missions.Get(record.StationId, reversed: false) != null)
                        SetWaiting(false, "Wait until " + stationName + " has no operation in progress, then visit it.");
                    else if (triggers.IsPassed("sinkhole1_created"))
                        SetWaiting(false, "The station visit already triggered this raid. There is no current offer.");
                    else
                        SetWaiting(true, "Select " + stationName + " and start a regular station visit.");
                    info.Outcome = "Failure cancels the raid and sets RealWare reputation to −50. Recover to +75 and visit again.";
                    return null;
                // StorySystem.MissionFinished reveals Hive and creates these three operations together.
                case "hiv_2_bifrost":
                case "hiv_2_telegraph":
                case "hiv_2_rokosz":
                    ScriptedOffer("hiv_1_cold_war", "The game reveals Hive and opens its three follow-up operations together.");
                    break;
                case "hiv_3_awakened":
                    EarthCaptureOffer("Hive", "Hive_2");
                    info.Activation = "Finish all three operations, " + QuestStoryName("hiv_2_bifrost") + ", " +
                        QuestStoryName("hiv_2_telegraph") + " and " + QuestStoryName("hiv_2_rokosz") + ". " + info.Activation;
                    break;
                // RealWare_After_light_delay runs the shared mission-creation dialogue after one day.
                case "rwa_4a_whirl":
                case "rwa_4b_odoacer":
                    ScriptedOffer("rwa_3_light", "Wait one in-game day after RealWare enters the follow-up phase. " +
                        "Read the calls from Angus and Shedu Thousand on the space HUD. The game opens both " +
                        QuestStoryName("rwa_4a_whirl") + " and " + QuestStoryName("rwa_4b_odoacer") + ".");
                    if (mission == null && !finished && triggers.TimeEventMap.TryGetValue("RealWare_8", out var phaseStarted))
                    {
                        double hours = (phaseStarted.AddDays(1) - game.Get<SpaceTime>().Time).TotalHours;
                        SetWaiting(hours <= 0, hours > 0
                            ? "RealWare's one-day delay has " + Math.Ceiling(hours) + " in-game hours remaining."
                            : "The one-day delay has elapsed. Return to the space HUD for the calls from Angus and Shedu Thousand.");
                    }
                    break;
                case "rwa_5a_glass":
                    EarthCaptureOffer("RealWare", "RealWare_10", "rwa_4a_whirl");
                    break;
                case "rwa_5b_carnage":
                    EarthCaptureOffer("SheduThousand", "SheduThousand_3", "rwa_4b_odoacer");
                    break;
                case "civ_2_spark_flame":
                    var ancom = factions.Get("AnCom", logMissing: false);
                    string power = ancom == null ? "" : " AnCom currently has " + ancom.Power + " power.";
                    info.Activation = JoinQuestDetails(info.Activation,
                        "The Civil Resistance posts this operation during its campaign to weaken AnCom. Jane supplies a " +
                        QuestItemName("quest_red_chip") + " and unlocks the operation after AnCom's power falls to the higher of " +
                        "3,000 or 80% of its power when Jane first contacted you." + power);
                    if (mission?.IsBlocked == true)
                        launchBlock = "Wait for Jane to clear the operation after AnCom loses enough power.";
                    break;
            }

            if (!string.IsNullOrEmpty(record.StationId) && record.Id != "tutorial_1_defense" && record.Id != "tutorial_2_revenge")
            {
                var station = stations.Get(mission?.StationId ?? record.StationId, logMissing: false);
                string planetName = station == null ? "" : " in " + QuestLabel("spaceobject." + station.SpaceObjectId + ".orbitname", station.SpaceObjectId + " orbit");
                info.Activation = JoinQuestDetails(info.Activation,
                    "Once offered, select " + stationName + planetName + " on the space map and choose Start Operation.");
            }

            string[] allItems = RequiredStoryItems(record.ItemsRequirement);
            string[] anyItems = RequiredStoryItems(record.ItemsRequirementAny);
            if (allItems.Length == 0 && anyItems.Length == 0) return launchBlock;

            string requirements = allItems.Length == 0 ? "" : string.Join(", ", allItems.Select(QuestItemName));
            if (anyItems.Length > 0)
            {
                if (requirements.Length > 0) requirements += ", plus ";
                requirements += "at least one of " + string.Join(" or ", anyItems.Select(QuestItemName));
            }
            info.Activation = JoinQuestDetails(info.Activation, "Before starting, put " + requirements + " in the selected mercenary's inventory.");
            string equipmentSource = record.Id switch
            {
                "rwa_1_covert" => "RealWare sends the " + QuestItemName("quest_emp_turret") + " to Magnum cargo after its briefing.",
                "rwa_4a_whirl" => "Completing " + QuestStoryName("rwa_3_light") + " puts the " + QuestItemName("quest_bomb_briefcase") + " in Magnum cargo.",
                "xio_3_bram_ruins" => "Completing " + QuestStoryName("xio_2_madness") + " unlocks production of " + QuestItemName("phase_bomb") + ".",
                _ => null
            };
            if (equipmentSource != null) info.Activation = JoinQuestDetails(info.Activation, equipmentSource);
            if (mission == null || mission.IsBlocked || finished) return launchBlock;

            // PrepareRaidScreen validates one selected inventory, never the combined cargo/roster.
            var ready = mercenaries.Values.FirstOrDefault(m => m?.CreatureData?.Inventory != null &&
                m.State == MercenaryState.None && !string.IsNullOrEmpty(m.MercClassId) &&
                allItems.All(id => m.CreatureData.Inventory.GetSpecificItemCount(id) > 0) &&
                (anyItems.Length == 0 || anyItems.Any(id => m.CreatureData.Inventory.GetSpecificItemCount(id) > 0)));
            if (ready != null)
            {
                info.Activation = JoinQuestDetails(info.Activation, string.IsNullOrEmpty(ready.AgentName)
                    ? "One ready mercenary already carries the required loadout."
                    : ready.AgentName + " already carries the required loadout.");
                return launchBlock;
            }

            return "Mission posted at " + stationName + ". Equip the required items on one mercenary before launch.";
        }

        private static string[] RequiredStoryItems(List<string> items) =>
            (items ?? Enumerable.Empty<string>()).Where(id => !string.IsNullOrEmpty(id)).Distinct(StringComparer.Ordinal).ToArray();

        private static IReadOnlyList<QuestTrackerItem> QuestStoryRequiredItems(StoryMissionRecord record)
        {
            var items = new List<QuestTrackerItem>();
            var added = new HashSet<string>(StringComparer.Ordinal);
            string[] all = RequiredStoryItems(record.ItemsRequirement);
            string[] any = RequiredStoryItems(record.ItemsRequirementAny);
            foreach (string id in all) Add(id, "Carry 1");
            // An item from both lists satisfies the ANY group whenever the ALL group is met.
            if (!any.Any(added.Contains))
                foreach (string id in any) Add(id, any.Length > 1 ? "Carry one of these" : "Carry 1");

            if (record.WinCondition == WinCondition.ItemInInventoryById && record.WinConditionParameters?.Count >= 2 &&
                int.TryParse(record.WinConditionParameters[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out int count) && count > 0)
                Add(record.WinConditionParameters[0], "Recover " + count);

            // These scenarios supply their item goals at runtime instead of using the mission record.
            switch (record.Id)
            {
                case "xio_1_sinkhole":
                    Add("quest_skull_xiomara", "Apply before the visit");
                    Add("quest_secret_data", "Recover 3 during the raid");
                    break;
                case "xio_2_madness":
                    Add("quest_dislocator_part", "Recover 4 during the raid");
                    break;
                case "anc_3_reload":
                    Add(Data.StoryVars.ReloadAntiQmorphDeviceId, "Find and install");
                    break;
                case "anc_5_sonnen":
                    Add(Data.StoryVars.SonnenAndreevDeviceId, "Used on one route");
                    break;
                case "hiv_1_cold_war":
                    Add(Data.StoryVars.ColdWarRedChipItemId, "Find and install 3");
                    break;
                case "hiv_2_telegraph":
                    Add(Data.StoryVars.TelegraphHelstromIndexId, "Find and install");
                    break;
                case "hiv_3_awakened":
                    Add(Data.StoryVars.HiveAwakenedEmitterItemId, "Find and install");
                    break;
                case "rwa_3_light":
                    Add(Data.StoryVars.LightEipshwitzHeadId, "Unlocks the bomb workbench");
                    Add(Data.StoryVars.LightPhaseBombId, "Install during the raid");
                    break;
            }
            return items.AsReadOnly();

            void Add(string id, string instruction)
            {
                if (!string.IsNullOrEmpty(id) && added.Add(id))
                    items.Add(new QuestTrackerItem(id, instruction));
            }
        }

        private static string JoinQuestDetails(string text, string line) => string.IsNullOrEmpty(text) ? line : text + "\n" + line;

        private static readonly Regex QuestObjectiveMarkup = new("</?(?:b|i|color|size)(?:=[^>]+)?>", RegexOptions.IgnoreCase);

        private static string DescribeStoryObjectives(StoryMissionRecord record)
        {
            string prefix = "story." + record.Id;
            // ManageRaidScreen uses many later .objective keys for victory messages.
            // Add only the later keys that denote another actionable phase of a raid.
            string[] keys = record.Id switch
            {
                "xio_1_sinkhole" or "xio_2_madness" or "civ_3_iron_broom" or "civ_5b_sacred" or "tez_2_interplan" =>
                    new[] { ".objective0", ".objective1" },
                "civ_2_spark_flame" => new[] { ".objective0", ".objective1", ".objective2" },
                "hiv_2_telegraph" => new[] { ".objective0", ".objective1", ".objective2", ".objective3" },
                _ => new[] { ".objective0" }
            };
            var objectives = keys.Select(key => QuestLabel(prefix + key, "")).Where(line => !string.IsNullOrWhiteSpace(line)).ToList();
            switch (record.Id)
            {
                case "xio_4_topil":
                    objectives.Add("Destroy all parts of Topilzin.");
                    break;
                case "anc_4_deadman":
                    objectives.Add("Kill Ian Fraser before the " + Data.StoryVars.DeadmanTurnsCount + "-turn countdown ends.");
                    break;
                case "rwa_3_light":
                    objectives.Add("Evacuate within " + Data.StoryVars.LightTurnsToEscape + " turns of arming the bomb.");
                    break;
                case "rwa_4b_odoacer":
                    objectives.Add("Evacuate HIS Ares within " + Data.StoryVars.OdoacerTurnsToEscape + " turns of starting the bomb timer.");
                    break;
            }
            if (objectives.Count == 0) objectives.Add(QuestLabel(prefix + ".desc", ""));
            string text = string.Join("\n", objectives.Select(line => QuestObjectiveMarkup.Replace(line.ConvertBrToNewLine(), "")).Distinct());
            return text.Length <= 2048 ? text : text.Substring(0, 2047) + "…";
        }
    }
}
