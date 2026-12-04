using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using MGSC;

namespace ImperiumOfMan
{
    public static partial class Plugin
    {
        private static readonly string[] CommunityAndAnarchySupplies =
        {
            "anc_quasi_pistol_1", "quasi_basic_ammo", "quasi_sensor_device", "nanorobot_grenade", "nanorobot_grenade"
        };

        private static string QuestStoryRewards(StoryMissionRecord record, Mission mission)
        {
            if (record.QuestlineOwnerId == HeresyCampaign.PlayerIdentity)
                return "Verified evidence for the Writ of Heresy. No item payout or faction reputation change.";

            // Native story missions pay the complete list of instantiated items to cargo on victory.
            string items = mission?.RewardItems == null ? FormatQuestPrizeTemplates(record.PrizeItems) :
                FormatQuestPrizeItems(QuestPrizeCounts(mission.RewardItems.Where(item => item != null)
                    .Select(item => (item.Id, Count: (int)item.StackCount))));
            var lines = new List<string> { string.IsNullOrEmpty(items) ? "No fixed item payout." : items };

            if (mission != null)
            {
                var reputation = new List<string>();
                if (mission.BeneficiaryReputationDelta != 0)
                    reputation.Add(FormatQuestReputation(mission.BeneficiaryReputationDelta, mission.BeneficiaryFactionId));
                if (mission.VictimReputationDelta != 0)
                    reputation.Add(FormatQuestReputation(mission.VictimReputationDelta, mission.VictimFactionId));
                if (reputation.Count != 0)
                    lines.Add("Base reputation changes are " + string.Join(" and ", reputation) + ".");
            }
            else
            {
                lines.Add("The game sets base reputation changes when it creates the mission using the target faction's power, difficulty and News Analytics bonus.");
            }

            if (QuestStoryUnlocksPhaseBomb(record.Id))
                lines.Add("Unlocks fabrication of " + QuestItemName("phase_bomb") + ".");

            switch (record.Id)
            {
                case "rwa_3_light":
                    lines.Add(QuestItemName("quest_bomb_briefcase") + " is delivered to cargo for the next assignment.");
                    break;
                case "rwa_1_covert":
                    lines.Add("The story applies a further −100 reputation with " + QuestFactionName("AnCom") + ".");
                    break;
                case "anc_1_comm_anarchy":
                    lines.Add("The story applies a further −70 reputation with " + QuestFactionName("AnCom") + ".");
                    lines.Add("After two sets of three kills on the first deck, you can collect two scripted supply capsules. " +
                        "They contain " + FormatQuestPrizeTemplates(CommunityAndAnarchySupplies) + ".");
                    break;
                case "rwa_5b_carnage":
                    lines.Add("The story sets reputation with " + QuestFactionName("SheduThousand") + " to the minimum.");
                    break;
                case "civ_4a_icepick":
                    lines.Add("The story sets reputation with " + QuestFactionName("CivilUnity") + " to the minimum.");
                    break;
                case "civ_5b_sacred":
                    lines.Add("The story sets reputation with " + QuestFactionName("GodBuilders") +
                        " to the maximum and reputation with other active factions to the minimum.");
                    break;
                case "tez_6_erad":
                    lines.Add("The story sets reputation with " + QuestFactionName("ChurchGannix") + ", " +
                        QuestFactionName("Emeraldlight") + " and " + QuestFactionName("Tezctlan") + " to −100.");
                    break;
                case "xio_5_shattered":
                    lines.Add("The story sets reputation with all factions except " + QuestFactionName("XiomaraMasks") + " to the minimum.");
                    break;
            }

            return string.Join("\n", lines);
        }

        private static IReadOnlyList<QuestTrackerItem> QuestStoryRewardItems(StoryMissionRecord record, Mission mission)
        {
            if (record.QuestlineOwnerId == HeresyCampaign.PlayerIdentity) return Array.Empty<QuestTrackerItem>();

            var rewards = (mission?.RewardItems == null ? QuestTemplateRewardItems(record.PrizeItems) : mission.RewardItems
                .Where(item => item != null && !string.IsNullOrEmpty(item.Id))
                .Select(item => new QuestTrackerItem(item.Id, QuestRewardItemCount(item.StackCount), item))).ToList();

            if (record.Id == "rwa_3_light") rewards.Add(new QuestTrackerItem("quest_bomb_briefcase"));
            if (QuestStoryUnlocksPhaseBomb(record.Id)) rewards.Add(new QuestTrackerItem("phase_bomb", "Recipe"));
            if (record.Id == "anc_1_comm_anarchy") rewards.AddRange(QuestTemplateRewardItems(CommunityAndAnarchySupplies));
            return rewards;
        }

        private static IReadOnlyList<QuestTrackerItem> QuestStrategyRewardItems(FactionStrategyRecord strategy)
        {
            string recipient = QuestPcpuRecipient(strategy);
            return recipient == null ? Array.Empty<QuestTrackerItem>() : QuestTemplateRewardItems(QuestPcpuPrizeItems(recipient)).ToArray();
        }

        private static IEnumerable<QuestTrackerItem> QuestTemplateRewardItems(IEnumerable<string> prizes) =>
            QuestPrizeTemplateCounts(prizes).Select(prize => new QuestTrackerItem(prize.Id, QuestPrizeIsAmmo(prize.Id)
                ? (prize.Count == 1 ? "1 stack" : $"{prize.Count} stacks") : QuestRewardItemCount(prize.Count)));

        private static string QuestRewardItemCount(int count) => count > 1 ? $"×{count}" : null;

        private static bool QuestStoryUnlocksPhaseBomb(string storyId) =>
            storyId is "rwa_3_light" or "xio_2_madness" or "tez_2_interplan" or "anc_3_reload" or "hiv_2_bifrost";

        private static string FormatQuestReputation(float delta, string factionId) =>
            delta.ToString("+0.##;-0.##;0", CultureInfo.CurrentCulture) + " with " + QuestFactionName(factionId);

        private static IEnumerable<(string Id, int Count)> QuestPrizeTemplateCounts(IEnumerable<string> ids) =>
            QuestPrizeCounts((ids ?? Enumerable.Empty<string>()).Select(id => (id, 1)));

        private static IEnumerable<(string Id, int Count)> QuestPrizeCounts(IEnumerable<(string Id, int Count)> prizes) =>
            prizes.Where(prize => !string.IsNullOrEmpty(prize.Id)).GroupBy(prize => prize.Id, StringComparer.Ordinal)
                .Select(group => (group.Key, group.Sum(item => item.Count)));

        private static string FormatQuestPrizeTemplates(IEnumerable<string> ids) =>
            FormatQuestPrizeItems(QuestPrizeTemplateCounts(ids), templates: true);

        private static string FormatQuestPrizeItems(IEnumerable<(string Id, int Count)> prizes, bool templates = false) =>
            string.Join(", ", prizes.Select(prize =>
            {
                string title = QuestItemName(prize.Id);
                if (templates && QuestPrizeIsAmmo(prize.Id))
                    return prize.Count == 1 ? $"1 full stack of {title}" : $"{prize.Count} full stacks of {title}";
                return prize.Count == 1 ? title : $"{prize.Count} × {title}";
            }));

        private static bool QuestPrizeIsAmmo(string id) =>
            (Data.Items?.GetRecord(id) as CompositeItemRecord)?.GetRecord<AmmoRecord>() != null;

        private static string QuestStoryRewardPools(StoryMissionRecord record, Mission mission) =>
            SummarizeQuestDatadiskPools(record.PrizeItems, mission?.RewardItems);

        private static string QuestStrategyRewardPools(FactionStrategyRecord strategy)
        {
            string recipient = QuestPcpuRecipient(strategy);
            return recipient == null ? null : SummarizeQuestDatadiskPools(QuestPcpuPrizeItems(recipient), null);
        }

        private static IReadOnlyList<QuestTrackerItem> QuestStoryPoolItems(StoryMissionRecord record, Mission mission) =>
            QuestDatadiskPoolItems(record.PrizeItems, mission?.RewardItems);

        private static IReadOnlyList<QuestTrackerItem> QuestStrategyPoolItems(FactionStrategyRecord strategy)
        {
            string recipient = QuestPcpuRecipient(strategy);
            return recipient == null ? Array.Empty<QuestTrackerItem>() : QuestDatadiskPoolItems(QuestPcpuPrizeItems(recipient), null);
        }

        private static IReadOnlyList<QuestTrackerItem> QuestDatadiskPoolItems(IEnumerable<string> prizeIds,
            IReadOnlyList<BasePickupItem> actualItems) => QuestDatadiskPools(prizeIds, actualItems)
                .Where(pool => pool.Disk.UnlockType == DatadiskUnlockType.ProductionItem)
                .SelectMany(pool => pool.Disk.UnlockIds)
                .Where(id => !string.IsNullOrEmpty(id) && Data.Items?.GetRecord(id) is CompositeItemRecord or ItemRecord)
                .Distinct(StringComparer.Ordinal).Select(id => new QuestTrackerItem(id)).ToArray();

        private static IEnumerable<(string ItemId, DatadiskRecord Disk, int Count)> QuestDatadiskPools(
            IEnumerable<string> prizeIds, IReadOnlyList<BasePickupItem> actualItems)
        {
            var ids = actualItems == null ? prizeIds ?? Enumerable.Empty<string>() :
                actualItems.Where(item => item != null).Select(item => item.Id);
            foreach (var prize in ids.Where(id => !string.IsNullOrEmpty(id)).GroupBy(id => id, StringComparer.Ordinal))
            {
                var disk = (Data.Items?.GetRecord(prize.Key) as CompositeItemRecord)?.GetRecord<DatadiskRecord>();
                if (disk?.UnlockIds?.Count > 0) yield return (prize.Key, disk, prize.Count());
            }
        }

        private static string SummarizeQuestDatadiskPools(IEnumerable<string> prizeIds, IReadOnlyList<BasePickupItem> actualItems)
        {
            // ItemFactory chooses an UnlockIds slot independently for every datadisk instance.
            var pools = new List<string>();
            foreach (var (itemId, disk, count) in QuestDatadiskPools(prizeIds, actualItems))
            {
                string chip = QuestItemName(itemId);
                string entries = string.Join(", ", disk.UnlockIds.GroupBy(id => id, StringComparer.Ordinal).Select(entry =>
                    entry.Count() == 1 ? QuestDatadiskUnlockName(disk, entry.Key) :
                    $"{QuestDatadiskUnlockName(disk, entry.Key)} ({entry.Count()} entries)"));
                string amount = count == 1 ? chip : $"{count} × {chip}";
                string pool = disk.UnlockIds.Count == 1 ? $"{amount} always unlocks {entries}." :
                    $"{amount} · One unlock per chip from {disk.UnlockIds.Count} equally weighted entries\n{entries}";

                if (actualItems != null && disk.UnlockIds.Count > 1)
                {
                    var selected = actualItems.Where(item => item?.Id == itemId)
                        .Select(item => item.Comp<DatadiskComponent>()?.UnlockId)
                        .Where(id => !string.IsNullOrEmpty(id)).Select(id => QuestDatadiskUnlockName(disk, id)).ToArray();
                    if (selected.Length != 0) pool += "\nThis offer rolled " + string.Join(", ", selected) + ".";
                }

                pools.Add(pool);
            }

            return string.Join("\n\n", pools);
        }

        private static string QuestDatadiskUnlockName(DatadiskRecord disk, string id) => disk.UnlockType switch
        {
            DatadiskUnlockType.Mercenary => QuestLabel("spec." + id + ".name", id),
            DatadiskUnlockType.MercenaryClass => QuestLabel("class." + id + ".name", id),
            _ => QuestItemName(id)
        };
    }
}
