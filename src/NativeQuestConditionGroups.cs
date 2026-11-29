using System;
using System.Collections.Generic;
using System.Linq;

namespace ImperiumOfMan.QuestTracking
{
    // Native QuestlineSystem.IsConditionsPassed combines all SFinishMissionAny
    // parameters into ONE disjunction, ANDed with every other condition.
    internal sealed class NativeQuestCondition
    {
        internal readonly QuestRequirement Requirement;
        internal readonly QuestRequirementTruth Truth;
        internal readonly bool IsAlternative;
        internal NativeQuestCondition(QuestRequirement requirement, QuestRequirementTruth truth, bool alternative = false)
        { Requirement = requirement; Truth = truth; IsAlternative = alternative; }
    }

    internal static class NativeQuestConditionGroups
    {
        internal static void Pack(IEnumerable<NativeQuestCondition> source,
            List<QuestRequirementGroup> groups, Dictionary<string, QuestRequirementTruth> truth)
        {
            var rows = source.ToArray();
            var all = rows.Where(r => !r.IsAlternative).ToArray();
            var any = rows.Where(r => r.IsAlternative).ToArray();
            // Bound pathological third-party definitions without turning omitted
            // alternatives into additional mandatory groups.
            int available = Math.Max(0, 32 - groups.Count);
            if (available == 0) return;
            int allCapacity = Math.Max(0, available - (any.Length > 0 ? 1 : 0)) * 32;
            var retained = all.Take(allCapacity).ToList();
            if (all.Length > allCapacity && retained.Count > 0)
                retained[retained.Count - 1] = new NativeQuestCondition(
                    new QuestRequirement("native_omitted_all", "Additional native conditions not displayed"),
                    QuestRequirementTruth.Unknown);
            for (int i = 0; i < retained.Count; i += 32)
                Add(QuestRequirementMode.All, retained.Skip(i).Take(32));
            if (any.Length > 0 && groups.Count < 32)
            {
                var options = any.Take(32).ToList();
                if (any.Length > 32)
                    options[31] = new NativeQuestCondition(new QuestRequirement("native_omitted_any",
                        "Additional alternative conditions not displayed"), QuestRequirementTruth.Unknown, true);
                Add(QuestRequirementMode.Any, options);
            }
            void Add(QuestRequirementMode mode, IEnumerable<NativeQuestCondition> items)
            {
                var list = items.ToArray();
                if (list.Length == 0) return;
                groups.Add(new QuestRequirementGroup(mode, list.Select(r => r.Requirement).ToArray()));
                foreach (var row in list) truth[row.Requirement.Id] = row.Truth;
            }
        }
    }
}
