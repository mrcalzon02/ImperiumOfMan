using System;
using System.Collections.Generic;
using System.Linq;
using ImperiumOfMan.QuestTracking;
using MGSC;

namespace ImperiumOfMan
{
    public static partial class Plugin
    {
        private const string PcpuHandoffPrefix = "quest_ancom_data_";
        private const string TutorialRevenge = "tutorial_2_revenge";
        private const string CovertOpsEspionage = "CovertOps_espionage";

        private static string QuestPcpuRecipient(string flag) =>
            flag != null && flag.StartsWith(PcpuHandoffPrefix, StringComparison.Ordinal) &&
            flag.Length > PcpuHandoffPrefix.Length ? flag.Substring(PcpuHandoffPrefix.Length) : null;

        private static string QuestPcpuRecipient(FactionStrategyRecord strategy) => strategy.WinConditions?
            .Where(condition => condition.Name == "SStoryTrigger")
            .Select(condition => QuestPcpuRecipient(condition.StrVal))
            .FirstOrDefault(factionId => factionId != null);

        private static string QuestPcpuItemName() => QuestItemName(Data.StoryVars?.TutorialAncomQuestItemId ?? "quest_ancom_data");

        private static (string Label, string RelatedQuestKey) DescribeQuestTrigger(PerkParameter condition,
            IReadOnlyDictionary<string, string[]> producers)
        {
            string flag = condition.StrVal;
            if (string.IsNullOrEmpty(flag)) return (null, null);

            // The station exchange script appends the station's actual owner ID to this prefix.
            string recipient = QuestPcpuRecipient(flag);
            if (condition.Name == "SStoryTriggerContains" && flag == PcpuHandoffPrefix)
                return ($"{QuestPcpuItemName()} has been handed over at a station", null);

            if (recipient != null && condition.Name == "SNoStoryTrigger")
                return ($"{QuestPcpuItemName()} has yet to be handed over to {QuestFactionName(recipient)}", null);

            if (recipient != null && condition.Name == "SStoryTrigger")
                return ($"Hand over {QuestPcpuItemName()} at a trade station owned by {QuestFactionName(recipient)}", null);

            if (condition.Name == "SStoryTrigger")
            {
                switch (flag)
                {
                    case "Finish_Tutorial":
                        return ($"Finish {QuestStoryName(TutorialRevenge)} and return to the ship, or skip the starting tutorial",
                            QuestTrackerApi.NativeKey(TutorialRevenge));
                    case CovertOpsEspionage:
                        return ($"Complete an Espionage contract for {QuestFactionName("AnCom")} with the " +
                            QuestItemName("quest_hacked_pcpu"), null);
                    case "shedu_no_story":
                        const string bramfaturas = "xio_3_bram_ruins";
                        return ($"Complete {QuestStoryName(bramfaturas)} at {QuestStationName("SinkholeOasis")}, awakening Mars's bramfatura",
                            QuestTrackerApi.NativeKey(bramfaturas));
                }
            }

            string[] missions;
            if (condition.Name == "SStoryTriggerContains")
                missions = producers.Where(pair => pair.Key.IndexOf(flag) >= 0).SelectMany(pair => pair.Value)
                    .Distinct(StringComparer.Ordinal).ToArray();
            else if (!producers.TryGetValue(flag, out missions))
                return (null, null);

            var titles = missions.Select(QuestStoryName).Distinct(StringComparer.Ordinal).ToArray();
            if (titles.Length == 0) return (null, null);
            string titleList = string.Join(" or ", titles);
            string questKey = missions.Length == 1 ? QuestTrackerApi.NativeKey(missions[0]) : null;
            return (condition.Name == "SNoStoryTrigger" ? $"Before completion of {titleList}" : $"Complete {titleList}", questKey);
        }

        private static string QuestStrategyHints(FactionStrategyRecord strategy)
        {
            string recipient = QuestPcpuRecipient(strategy);
            if (recipient != null)
            {
                string item = QuestPcpuItemName();
                string hints = $"Get {item} by completing {QuestStoryName(TutorialRevenge)} at {QuestStationName("RogueCity")}. " +
                    $"If you skipped the tutorial, look for {item} in the Magnum's cargo.\n" +
                    $"Dock at a trade station owned by {QuestFactionName(recipient)}, move the item into the station's exchange area, " +
                    "then choose Sell or Exchange.";
                if (recipient == "AnCom")
                    hints += $" The tutorial points to {QuestStationName("RebusSkyCity")} in Mars orbit if " +
                        $"{QuestFactionName(recipient)} still owns it.";
                return hints;
            }

            if (strategy.WinConditions?.Any(condition => condition.Name == "SStoryTrigger" && condition.StrVal == CovertOpsEspionage) == true)
            {
                return $"After {QuestFactionName("RealWare")}'s transmission, take an Espionage contract issued by {QuestFactionName("AnCom")}. " +
                    $"Recover the {QuestItemName("quest_hacked_pcpu")} that replaces the usual objective item and evacuate successfully.";
            }

            return null;
        }

        private static string QuestStrategyRewards(FactionStrategyRecord strategy)
        {
            string recipient = QuestPcpuRecipient(strategy);
            if (recipient == null || Data.StoryVars == null) return null;
            string reputation = $"{Data.StoryVars.TutorialAncomDataReputationReward:+0;-0;0} reputation with {QuestFactionName(recipient)}";
            string items = FormatQuestPrizeTemplates(QuestPcpuPrizeItems(recipient));
            return string.IsNullOrEmpty(items) ? reputation : reputation + "\n" + items;
        }

        // TradeSystem uses the first matching faction entry, then falls back to the tutorial rewards.
        private static IEnumerable<string> QuestPcpuPrizeItems(string recipient) =>
            Data.AnComDataRewards?.FirstOrDefault(reward => reward.Id == recipient)?.Items ??
            Data.StoryVars?.TutorialAncomRewardItems;
    }
}
