# Quest Tracker and Crafting Map

## Quest tracker

In version 1.1.18, open Spacecraft → Comms Node, Research or Occult Research, then click the inset right-side **QUESTS** button. It is enabled by default and attached to the ordinary module view as well as its upgrade tree. It is not displayed on the normal space-flight HUD or over unrelated windows. Disable under IOM - Interface → Campaign tools → Quest tracker. It is a read-only viewer of offered, completed and known dependent quests, not a quest engine. It supports search, pan, zoom and filters. Unknown private-script requirements remain unknown; other mods can provide metadata via the public API.

## Crafting map

Open the Crafting Map on the left edge of Production or its recipe picker. Search, pan, zoom, Focus and Fit; inspect upstream ingredients, alternative producers, downstream consumers, known patterns and capabilities. The live graph reads accepted installed recipes and does not invent unknown quantities.


### Quest graph use

- Highlighted/available and active quests are distinct from eligible-but-not-offered, locked, blocked, completed and alternate-route nodes. Unknown native or script-only requirements remain unknown, not assumed completed.
- Hover over a quest for its current reason; select it for issuer, location, objective, rewards and unlock conditions. The native mission offers and completion state are authoritative. Unlock requirements and objectives are separate; alternative routes retain OR connections.
- Search, filter by faction or status, pan, zoom, and use previous/next pages for large catalogs. The viewer is read-only and does not grant rewards or change progression. It stops catalog polling when collapsed.
- The built-in catalog covers Imperial, Chaos and Heresy arcs and supported native questlines. Other mods may publish definitions and observed state using [QuestTrackerApi v1](https://github.com/mrcalzon02/ImperiumOfMan/blob/f3fd9642031379951f5b2fc0f563371f1a4db5c3/QUEST_TRACKER_DESIGN.md). Disable the tracker independently of other mods via MCM; restart to apply the saved option.

1.1.15 corrected the earlier upgrade-tree-only binding and increased button readability. [Source](https://github.com/mrcalzon02/ImperiumOfMan/blob/f3fd9642031379951f5b2fc0f563371f1a4db5c3/src/Plugin.QuestTrackerUi.cs). Native compilation and API diagnostics passed; the later 1.1.18 headed test verified ordinary Comms access, visible quest cards and inspector updates.

---
[Home](https://github.com/mrcalzon02/ImperiumOfMan/wiki/Home) · Source: [development baseline](https://github.com/mrcalzon02/ImperiumOfMan/commit/8d05cf42e7d2fdf7d4fc53ad50298d176446a843) · [QUEST_TRACKER_DESIGN.md](https://github.com/mrcalzon02/ImperiumOfMan/blob/8d05cf42e7d2fdf7d4fc53ad50298d176446a843/QUEST_TRACKER_DESIGN.md) · [src/QuestTrackerApi.cs](https://github.com/mrcalzon02/ImperiumOfMan/blob/8d05cf42e7d2fdf7d4fc53ad50298d176446a843/src/QuestTrackerApi.cs) · [src/Plugin.CraftingTreeUi.cs](https://github.com/mrcalzon02/ImperiumOfMan/blob/8d05cf42e7d2fdf7d4fc53ad50298d176446a843/src/Plugin.CraftingTreeUi.cs) · [src/Plugin.CraftingDependencyResolver.cs](https://github.com/mrcalzon02/ImperiumOfMan/blob/8d05cf42e7d2fdf7d4fc53ad50298d176446a843/src/Plugin.CraftingDependencyResolver.cs)


### Current graph status

In 1.1.15 the Comms entry and catalog were observed, but the quest cards were blank. The 1.1.17 candidate explicitly positions cards within a bounded viewport, clips lines, and adds a FOCUS control to return to a selected quest. Drag to pan; use +/- or Ctrl+wheel to zoom. The 1.1.18 headed run loaded 152 quests, displayed three cards in the initial viewport, and successfully changed the inspector from Obtain PCPU to Awaiting by selecting a different card. Do not interpret a nonzero quest count as proof that the graph works.
