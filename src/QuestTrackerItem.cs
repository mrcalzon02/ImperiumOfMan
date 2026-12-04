namespace ImperiumOfMan
{
    internal sealed class QuestTrackerItem
    {
        internal string ItemId { get; }
        internal string Quantity { get; }
        internal object Item { get; }

        internal QuestTrackerItem(string itemId, string quantity = null, object item = null)
        {
            ItemId = itemId;
            Quantity = quantity;
            Item = item;
        }
    }
}
