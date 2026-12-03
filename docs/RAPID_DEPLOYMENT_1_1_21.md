# Combat Engineer: Rapid Deployment

Replace the old doorway-only active action with a passive extension of native inventory deployment. Existing saves retain the internal `iom_doorway_deployment` perk IDs, rank and XP; localized names and descriptions change. Remove the old action button, door-opening code and custom loading-timer adjustments.

Rank 1/2/3/4: 2/3/4/5 tile minimum deployment range respectively. Do not reduce any larger native IPlacementRange bonus and do not stack it with the new perk. Normal placement costs one AP; preserve native AP accounting, inventory consumption and actual per-machine activation behavior. No new activation delay, cooldown or resource requirement.

Eligibility: robotic AllySpawn packages (native and custom robots, drones, turrets and recovered chassis). Other mods' AllySpawn packages qualify when their target role has only Cyborg body types. Mines, keys, obstacle placement, revival kits and organic allies keep native range.

Public game 25651594, audit 47037116174-1: SelectPlaceableTarget.Configure assigns _maxRange; Process and ProceedTarget both check it and native HasClearPlacementLine. Extend that field only, with reviewed writable injection and independent optional Harmony owner. Use native successful TryPlaceObject result for XP; no second placement or AP consumption. If either required native hook is incompatible, the perk does not patch native placement.

Retain the five-call floor-spawn ABI repair from 48db724. Source changes and portable fixture results do not establish actual mission or deployment behavior. Require exact native compilation and in-game placement checks.
