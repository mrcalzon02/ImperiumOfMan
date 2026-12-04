using System;
using System.Collections.Generic;
using System.Linq;

namespace ImperiumOfMan.QuestTracking
{
    internal static class NativeQuestPresentation
    {
        // A single story objective and no competing entry mission is the quest
        // itself. Do not make a second card for the implementation phase.
        internal static string SingleMission(IEnumerable<(string Name, string Story)> conditions,
            IEnumerable<string> startMissions)
        {
            var values = conditions.ToArray();
            if (values.Length != 1 || (values[0].Name != "SFinishMission" && values[0].Name != "SFinishMissionAny") ||
                string.IsNullOrEmpty(values[0].Story)) return null;
            string id = values[0].Story;
            return startMissions.Where(s => !string.IsNullOrEmpty(s)).All(s => s == id) ? id : null;
        }

        internal static string LaunchEdge(string questKey, string missionKey, bool success, IEnumerable<string> completionLinks)
        {
            // A mission offered at quest start may itself be the objective that
            // completes that quest. Its start association is text, not a reverse edge.
            if (questKey == missionKey || (!success && completionLinks.Contains(missionKey, StringComparer.Ordinal)))
                return null;
            return questKey;
        }

        internal static string DescribeConditions(IEnumerable<NativeQuestCondition> conditions, string fallback)
        {
            var rows = conditions.ToArray();
            var required = rows.Where(row => !row.IsAlternative).Select(row => row.Requirement.Label).ToList();
            var alternatives = rows.Where(row => row.IsAlternative).Select(row => row.Requirement.Label).ToArray();
            if (alternatives.Length > 0)
            {
                string choice = string.Join(" or ", alternatives);
                required.Add(required.Count > 0 && alternatives.Length > 1 ? "(" + choice + ")" : choice);
            }
            return required.Count == 0 ? fallback : string.Join(" and ", required);
        }

        internal static QuestRequirementTruth CheckConditions(IEnumerable<NativeQuestCondition> conditions)
        {
            var rows = conditions.ToArray();
            var required = rows.Where(row => !row.IsAlternative).Select(row => row.Truth).ToArray();
            var alternatives = rows.Where(row => row.IsAlternative).Select(row => row.Truth).ToArray();
            if (required.Contains(QuestRequirementTruth.Unmet) ||
                (alternatives.Length > 0 && alternatives.All(value => value == QuestRequirementTruth.Unmet)))
                return QuestRequirementTruth.Unmet;
            if (required.Contains(QuestRequirementTruth.Unknown) ||
                (alternatives.Length > 0 && !alternatives.Contains(QuestRequirementTruth.Met)))
                return QuestRequirementTruth.Unknown;
            return QuestRequirementTruth.Met;
        }
    }
}
