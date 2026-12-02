# Release status and recent changes

## 1.1.20 candidate — direct-value MCM editor

Per-record actual statistics, ingredient and damage-type selectors, immediate recipe edits, and station material color pickers. Legacy multipliers are migration-only, no longer the exposed balancing interface. Native compilation and headed acceptance outstanding. [Patch notes](https://github.com/mrcalzon02/ImperiumOfMan/blob/main/docs/releases/PATCH_NOTES_1.1.20.md).

## 1.1.19 candidate — compact Saturn frontier

Keep the Starless March asteroid bases immediately outside Saturn's occupied orbital range. Replace the prior oversized orbit factors with native Saturn solar rails and a compact co-moving sector. Preserve campaign identities, local orbit models, and normal travel timing. Native compilation passed. The initial automatic headed run was cancelled; the exact compiled candidate has been resubmitted for travel and map verification. Steam remains 1.1.18. [Full 1.1.19 patch notes](https://github.com/mrcalzon02/ImperiumOfMan/blob/main/docs/releases/PATCH_NOTES_1.1.19.md).

## 1.1.18 Steam release — regional approaches and orbital height

Lower custom station geometry relative to its world anchor, correct native automatic orbital camera targeting, and give eleven facilities separate approach bodies in the Mars, Venus and Titan regions. Native station IDs and original mission templates remain unchanged. Native compilation and headed acceptance passed. Core30 verified all 27 model bindings, all eleven separate regional approaches, quest-card selection and four actual native arrivals. Original campaign files and package restoration passed. The exact tested package is published on [Steam Workshop](https://steamcommunity.com/sharedfiles/filedetails/?id=3754620214). Steam accepted the update and remote content readback confirmed the change. Source commit: `bf66f8d37f9f66ca646cb98c33812138fc2e4e01`. The dungeon minimap and full campaign playthrough remain unverified. See [System Map and Overdrive](https://github.com/mrcalzon02/ImperiumOfMan/wiki/System-Map-and-Overdrive).

## Rendering repairs under test — 1.1.17

The released 1.1.15 build's ordinary Comms QUESTS entry opens, and the observed catalog held 152 entries, but the graph displayed no cards. The subsequent 1.1.16 local candidate bound all 16 asteroid and three orbital attachment meshes and UV atlases and completed real travel to Ashmouth and Slag Vigil. However, the models were not properly framed after arrival and the quest graph still showed no cards. 1.1.16 was not published.

1.1.17 source replaces the oversized quest graph with explicitly positioned viewport-local cards and clipped connections, normalizes each campaign's column origin, and automatically focuses an actual quest. It also separates the asteroid's system rail from its own local native ship orbit, using the native Mars scene scale ratio for the close view. This is intended to preserve the established system route while placing the ship and default camera around the actual destination. The 1.1.17 test confirmed three visible cards and both native fringe arrivals, but the orbital framing remained at the edge. 1.1.18 corrected the remaining defects and passed the revised test.

Source: [quest rendering correction](https://github.com/mrcalzon02/ImperiumOfMan/commit/04c8fba44ce476e5a49690f6275e99bba9caa698) · [local orbital framing correction](https://github.com/mrcalzon02/ImperiumOfMan/commit/f868e2fea56c1bc248752cf45247ddfa9d7b0e2e).


## Version 1.1.15 — Steam release

The combined source at [f3fd96420313](https://github.com/mrcalzon02/ImperiumOfMan/commit/f3fd9642031379951f5b2fc0f563371f1a4db5c3) passed native compilation (zero warnings/errors), quest-tracker API diagnostics, and hash-verified local installation of all four runtime files. The exact package is now published on [Steam Workshop](https://steamcommunity.com/sharedfiles/filedetails/?id=3754620214), with a verified upload and remote readback. Native main-menu launch succeeded. Gameplay/visual acceptance remains outstanding. The earlier published GitHub release is [1.1.14 Overdrive](https://github.com/mrcalzon02/ImperiumOfMan/releases/tag/v1.1.14). Development source, local candidate, and public release are distinct.

| Area | Change | Verification |
|---|---|---|
| Quest menu | Right-side readable QUESTS button in ordinary Comms/Research/Occult Research modules and upgrade tree, optional default-on MCM setting | Native compile and API diagnostics passed; headed UI pending |
| Minimap | Guard native tile-icon lookup against custom variant indices; retain native fog and markers | Native API audited and compilation passed; raid rendering pending |
| Campaign | Inner Writ continuation: quests 21–30, 3–7 combat decks, endgame roster profiles, living extraction gate, authored raid captions | Source integrated and compiled; full playthrough pending |
| Field facilities | Native-compatible workbenches, kitchens and processing requests on intermediate decks | Source integrated; real placements and interactions pending |
| System map | Nine textured station/asteroid assets; 16 fringe bodies and three orbital attachments; Neith in Venus orbit | Asset geometry and binary checks passed; actual in-game screenshots pending |
| Travel | Overdrive ×1.0–×2.0 and heat/cooldown, opt-out | Included in 1.1.14 release and later source |
| Configuration | Existing optional MCM weapon, armor, item, recipe, drop, room and interface settings | See configuration page |
| Equipment and industry | Detailed equipment, cybernetics, occult fabrication, deployables and per-recipe balance references | See equipment and balance pages; availability follows native rewards, physical chips and requirements |

## Player reference

- [Quest campaigns](https://github.com/mrcalzon02/ImperiumOfMan/wiki/Quest-Campaigns) and [Writ of Heresy 21–30](https://github.com/mrcalzon02/ImperiumOfMan/wiki/Heresy-Campaign-Preview)
- [Quest tracker and crafting map](https://github.com/mrcalzon02/ImperiumOfMan/wiki/Quest-Tracker-and-Crafting-Map)
- [System map, asteroid model assignments and Overdrive](https://github.com/mrcalzon02/ImperiumOfMan/wiki/System-Map-and-Overdrive)
- [Rooms and configuration](https://github.com/mrcalzon02/ImperiumOfMan/wiki/Rooms-and-Configuration)
- [Balance evaluation](https://github.com/mrcalzon02/ImperiumOfMan/wiki/Balance-Evaluation), [Crafting and economy](https://github.com/mrcalzon02/ImperiumOfMan/wiki/Crafting-and-Economy), [Deployables](https://github.com/mrcalzon02/ImperiumOfMan/wiki/Deployables)

[Home](https://github.com/mrcalzon02/ImperiumOfMan/wiki/Home)
