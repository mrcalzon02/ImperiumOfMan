# Quest Tracker and Crafting Map

The QUESTS tab is available in Comms Node, Research and Occult Research by default. Disable under IOM - Interface → Campaign tools → Quest tracker. It is a read-only viewer of offered, completed and known dependent quests, not a quest engine. It supports search, pan, zoom and filters. Unknown private-script requirements remain unknown; other mods can provide metadata via the public API.

Open the Crafting Map on the left edge of Production or its recipe picker. Search, pan, zoom, Focus and Fit; inspect upstream ingredients, alternative producers, downstream consumers, known patterns and capabilities. The live graph reads accepted installed recipes and does not invent unknown quantities.

---
[Home](https://github.com/mrcalzon02/ImperiumOfMan/wiki/Home) · Source: [development baseline](https://github.com/mrcalzon02/ImperiumOfMan/commit/8d05cf42e7d2fdf7d4fc53ad50298d176446a843) · [QUEST_TRACKER_DESIGN.md](https://github.com/mrcalzon02/ImperiumOfMan/blob/8d05cf42e7d2fdf7d4fc53ad50298d176446a843/QUEST_TRACKER_DESIGN.md) · [src/QuestTrackerApi.cs](https://github.com/mrcalzon02/ImperiumOfMan/blob/8d05cf42e7d2fdf7d4fc53ad50298d176446a843/src/QuestTrackerApi.cs) · [src/Plugin.CraftingTreeUi.cs](https://github.com/mrcalzon02/ImperiumOfMan/blob/8d05cf42e7d2fdf7d4fc53ad50298d176446a843/src/Plugin.CraftingTreeUi.cs) · [src/Plugin.CraftingDependencyResolver.cs](https://github.com/mrcalzon02/ImperiumOfMan/blob/8d05cf42e7d2fdf7d4fc53ad50298d176446a843/src/Plugin.CraftingDependencyResolver.cs)
