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
    }
}
