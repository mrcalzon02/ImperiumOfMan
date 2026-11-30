# Imperial field facilities — long-raid crafting

## Player intent and schedule
The later campaign runs three to seven combat decks. Service decks are 2 for three/four floors; 2 and 4 for five/six; 2, 4 and 6 for seven. Each requests a normal workbench and kitchen/galley. One service deck requests specialized processing machinery where native recipes/prefabs support it. Entry and final objective decks are excluded. These are contested rooms, not safe zones or free resupply. Ingredients and recipes remain native.

## Runtime placement
The new-floor `DungeonBuilder.Populate` boundary follows geometry generation and precedes native obstacle/loot/enemy spawning. It selects clean Imperial procedural/story raids, including later campaign floors. Existing workstations count toward the schedule. Native obstacle GUIDs must round-trip to the actual prefab and match exactly one registered workbench recipe identifier via native component metadata. Discovery is conservative: name and literal field matching must be confirmed against the installed native component audit and headed play. Missing/ambiguous donors are logged and skipped, not replaced with fake visuals.

Workshop and utility rooms are preferred for benches, galley/quarters for kitchens, and industrial/laboratory rooms for processing. Reserve door, lift, objective, scripted and entry/exit cells. Require known footprints, wall-adjacent placement, clear service approach and unchanged walkable connectivity. Existing native obstacles and native dressing are retained. Bound candidate placement probes and connectivity checks. The later decorative machinery pass also reserves the service approaches. Save loads do not re-place new fixtures.

Existing custom Imperial machinery uses native Store interaction; it is not converted into an unverified crafting device. Native specialized machines can supply real processing interactions; custom machine-to-recipe binding needs the installed component audit before extension. No recipes, crafting costs, inventory, enemy AI, quest progression or loot multipliers are changed here.

MCM IOM - Rooms / Field facilities / Mid-mission crafting facilities: default On; restart required; newly generated floors only.

## Verification
Run native compilation and pure scheduling diagnostics. Inspect native workstation component type, recipe IDs, inventory/turn handling and native prefab lookup. Headed verification must demonstrate real placement and interaction of the workbench, kitchen and supported machines, ingredient consumption, produced items, persistence on reload, preserved room routes, and generation performance. The schedule requests facilities; it is not a guarantee that a safe placement or every native donor exists.
