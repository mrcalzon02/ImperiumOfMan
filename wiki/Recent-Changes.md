# Release status and recent changes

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
