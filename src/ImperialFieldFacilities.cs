using System;

namespace ImperiumOfMan
{
    [Flags]
    internal enum ImperialFacilityKind { None = 0, Workshop = 1, Galley = 2, Processing = 4 }

    internal static class ImperialFieldFacilities
    {
        // Ordinal among actual combat decks (no arrival/evacuation scenes).
        internal static ImperialFacilityKind ForDeck(int deck, int count)
        {
            if (count < 3 || deck < 2 || deck >= count || deck % 2 != 0)
                return ImperialFacilityKind.None;
            var result = ImperialFacilityKind.Workshop | ImperialFacilityKind.Galley;
            int processingDeck = Math.Max(2, Math.Min(count - 1, 2 * ((count + 2) / 4)));
            if (deck == processingDeck) result |= ImperialFacilityKind.Processing;
            return result;
        }

        internal static int StageNumber(string id)
        {
            if (string.IsNullOrEmpty(id) || !id.StartsWith("stage", StringComparison.Ordinal)) return -1;
            return int.TryParse(id.Substring(5), out int number) && number > 0 ? number : -1;
        }
    }
}
