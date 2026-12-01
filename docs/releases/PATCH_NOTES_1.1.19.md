# Imperium Reforged 1.1.19 — Compact Saturn frontier

**Build status:** Native compilation passed; headed travel verification is in progress. Steam Workshop remains on 1.1.18.

## Travel and system map

- Repositioned all sixteen Starless March asteroid destinations into four compact solar rails immediately beyond Saturn's occupied orbital region, rather than the previous distant layout.
- Calculated clearance using Saturn's native motion rail, local orbit envelopes, moons and custom station approaches. Each belt retains four independently visitable asteroid bases.
- Kept the bases moving alongside Saturn, reducing the risk of their relative positions drifting across the solar system during the campaign.
- Updated system-map rail scaling and existing saved fringe phases for the new layout.
- Retained normal native travel-duration calculation, Overdrive settings and all native planetary routes. Travel to Saturn itself is not artificially accelerated.

## Compatibility and retained fixes

- Existing asteroid and station IDs, Starless March quest order, ownership, inventories, mission interiors and logical faction-neighbour indices are retained.
- Independent station approaches around Mars, Venus and Titan remain in place.
- Lowered textured station models, native orbital camera alignment and the populated, selectable quest graph from 1.1.18 are retained.

## Verification

- Native source: `ab086a12c733f03a1c96cd68ecaaeefbf13c0e39`.
- Native build [46588486040](https://github.com/mrcalzon02/Dens-Mortis/actions/runs/46588486040) passed; exact delivery `ac5349fc1f8670a33eef33f1980557e8a5a9d5d4`.
- Candidate ZIP SHA-256: `20137f9cee9c8ac500ce60d61a7bbe3c6a9bc329454de85415aefc521e14e755`.
- The prior automatic headed job was cancelled before a game test. The new exact-package [headed test 46591211292](https://github.com/mrcalzon02/Dens-Mortis/actions/runs/46591211292) checks normal-speed travel estimates for all sixteen bases and all inter-base pairs, orbital clearance, quest-card selection and actual flight screenshots from Ashmouth, Slag Vigil and Ebon Crown.
- Provisional travel tuning targets are no more than seven campaign days from Saturn to a fringe base and three days between fringe bases. These are targets, not measured results.
- The current public Workshop version is still 1.1.18. Dungeon minimap and complete campaign playthrough verification remain outstanding.

[Player wiki — System Map and Overdrive](https://github.com/mrcalzon02/ImperiumOfMan/wiki/System-Map-and-Overdrive)
