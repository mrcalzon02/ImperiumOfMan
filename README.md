# Imperium of Man — Imperium Reforged

**A Warhammer 40,000 content and systems overhaul for Quasimorph.**

The Magnum finds itself caught between the expanding authority of the Imperium of Man, the forces of Chaos Undivided, and the existing corporations of the Solar System. Fight for competing factions, change the ownership of industrial facilities, acquire specialist equipment, develop new mercenary classes, and turn the Magnum into a mobile manufacturing and combat-support platform.

Imperium Reforged expands the existing Quasimorph campaign rather than replacing it. Its factions, equipment, industry, missions, research and ship upgrades interact with the game's native technology, reputation, trade, crafting and tactical systems.

[**Steam Workshop — subscribe to Imperium Reforged**](https://steamcommunity.com/sharedfiles/filedetails/?id=3754620214) · [Player wiki](https://github.com/mrcalzon02/ImperiumOfMan/wiki) · [GitHub releases](https://github.com/mrcalzon02/ImperiumOfMan/releases)

## What the mod adds

| Content | Overview |
| --- | --- |
| Factions | Imperium of Man and Chaos Undivided, with their own territory, soldiers, equipment, trade and technology progression |
| Story campaigns | 50 authored faction quests across three connected or competing arcs, with alternate objectives and territorial consequences |
| Equipment | Imperial weapons and armor through Tech 11; Chaos weapons and armor through Tech 10; specialist ammunition, tools and consumables |
| Mercenary classes | Necromancer, Combat Engineer and Vigils, with unlockable class chips and ranked perks |
| Industry | Expanded manufacturing, recycling, raw-material processing, freight and station economies, including native factions |
| Occult systems | Six research capabilities, Chaos patterns, rituals, clone harvesting and supernatural manufacturing |
| Ship systems | Orbital fire support, supply and mercenary drops, security intrusion, turret upgrades and travel Overdrive |
| Exploration | Custom installations, asteroid outposts, faction-specific interiors, expanded raid layouts and station artwork |
| Interfaces | Quest tracker, interactive crafting dependency map, raid call-in controls and optional Mod Configuration Menu integration |

## Factions and story campaigns

### The Imperium of Man

Work for the Imperial authorities to acquire reputation, requisitions, equipment patterns and access to increasingly advanced formations. Imperial progression runs through eleven technology tiers, from the Planetary Defence Force to the Golden Paladins of the Grey Knights.

**The Inner Writ** is a twenty-quest campaign to secure the inner system's provisioning, manufacturing and shipping infrastructure. Recover evidence, sabotage hostile installations, escort witnesses, defeat garrisons and secure industrial assets. Some missions offer alternate objectives which can affect faction standing, ownership and subsequent story routes.

**The Writ of Heresy** continues the Imperial campaign with ten endgame missions after completion of The Inner Writ. The Magnum faces the very Imperial formations it previously fought alongside, progressing from Guard forces to the highest-tier Imperial specialists. These are endgame encounters, not a reset of the player's progression.

### Chaos Undivided

Chaos Undivided offers its own technology progression, occupied installations, enemy formations and equipment. Acquire Warp Scrip, pact components and fabrication salvage; trade with Chaos-controlled stations; and develop equipment through rituals and production patterns.

**The Starless March** is a twenty-quest campaign through contested installations and the outer-system fringe. Its missions include alternate routes, faction claims and escalating encounters with Chaos forces. The Chaos equipment progression culminates in the opportunity to recover Shadowblade from Be'lakor at Black Meridian.

[Campaigns and alternate routes](wiki/Quest-Campaigns.md) · [The Writ of Heresy](wiki/Heresy-Campaign-Preview.md) · [Chaos enemies and pacts](wiki/Chaos-Enemies-and-Pacts.md)

## Weapons, armor and specialist formations

The equipment catalog is built around recognizable Imperial military organizations, with distinct protection profiles, weapons and tactical roles. The documented catalog includes 27 Imperial weapons, 53 Imperial armor pieces, 10 Chaos weapons and 40 Chaos armor pieces, in addition to ammunition, utilities and manufacturing components.

| Imperial tech | Formations and equipment |
| ---: | --- |
| 1–2 | Planetary Defence Force and Cadian Guardsmen — Lasguns, flak armor and fragmentation grenades |
| 3 | Adeptus Arbites, Valhallan Ice Warriors and Steel Legion — Judgement shotguns, shock mauls, winter equipment and sealed poison-resistant armor |
| 4 | Elysian Drop Troops — lightweight drop armor, compact lascarbines and Long-Las support |
| 5 | Death Korps of Krieg — siege weapons, trench armor and combat-engineering equipment |
| 6 | Tempestus Scions — hot-shot lasguns, carapace armor and targeting implants |
| 7 | Adeptus Mechanicus Skitarii — Galvanic Rifles, Arc Rifles, Auspex scanners and field repair kits |
| 8 | Adepta Sororitas — bolters, flamers, fire-resistant power armor and devotional utilities |
| 9 | Ordo Xenos — inquisitorial carapace, Power Blades and suppressed Needle Pistols |
| 10 | Grey Knights — Terminator armor, Nemesis Force Swords, Psycannons and Aegis Wards |
| 11 | Golden Paladins — upgraded Terminator armor, weapons and Golden Aegis Wards |

Equipment is acquired through trade, mission rewards, eligible loot and manufacture. Physical requisition chips select individual recipes from their associated pools; reaching a technology tier is not the same as learning every manufacturing pattern.

The mod also expands cybernetics and tactical devices, with 38 implants and ten replacement parts in the documented cybernetics catalog, including active abilities and multi-socket prostheses. Deployable support includes new Arc and Lance sentries, drones and industrial droids alongside native machinery.

[Imperial weapons](wiki/Imperial-Weapons.md) · [Imperial armor](wiki/Imperial-Armor.md) · [Chaos equipment](wiki/Chaos-Equipment.md) · [Utilities and ammunition](wiki/Utilities-and-Ammunition.md) · [Cybernetics](wiki/Cybernetics.md) · [Deployables](wiki/Deployables.md)

## Mercenary classes

Three additional classes are earned through eligible contracts and physical class chips rather than being immediately available at character creation. Their perks have Basic, Advanced, Master and Legend ranks.

- **Necromancer:** bind fallen bodies into temporary supernatural allies, strengthen and sustain them through occult abilities, or expend them for a final attack.
- **Combat Engineer:** repair friendly machines, recover damaged chassis, reclaim wrecks and use Rapid Deployment to extend the native placement range of eligible mechanical allies. Rapid Deployment uses the ordinary inventory deployment action without introducing an additional activation delay.
- **Vigils:** specialize in supernatural containment, slowing Quasimorphosis, suppressing ordinary breaches and marking creatures for banishment.

[Class unlocks and abilities](wiki/Mercenary-Classes.md) · [Current Rapid Deployment implementation](src/Plugin.RapidDeployment.cs)

## Manufacturing, industry and logistics

The Magnum can develop its own supply chains from raw materials to finished equipment. The expanded economy connects Imperial facilities and existing corporate manufacturers rather than treating the new faction's equipment as isolated loot.

- **Material processing:** obtain and refine ore, water, metal, silicates, conductive materials and biomass. Separate biomass into cellulose, oil and chemical extracts; manufacture plastics, rubber, textiles, glass, fuels and explosives.
- **Component manufacture:** produce armor plate, fittings, liners, power cells, electronic assemblies, ammunition components and mechanical parts.
- **Finished products:** fabricate weapons, armor, munitions, cybernetics, medical supplies, repair kits, food and deployable machinery from learned patterns and available materials.
- **Recycling:** recover eligible organic waste and equipment salvage, and open Ore Cargo for raw feedstocks. Finished Corpse Starch and Dirty Corpse Starch are final products, not biomass recovery inputs.
- **Station economy:** factories and depots manufacture, stock and ship goods through technology-gated production lines. Capture and ownership can affect supply. Expanded native-faction industry covers armories, electronics, pharmaceuticals, cybernetics, maintenance and automata.

The basic ore and water production recipes provide a starting foundation aboard the Magnum; more advanced manufacturing retains the applicable research, material and recipe requirements.

[Crafting and economy](wiki/Crafting-and-Economy.md) · [Manufacturers and freight](wiki/Manufacturers-and-Freight.md) · [Magnum recipe reference](wiki/Magnum-Recipe-Reference.md) · [Station recipe reference](wiki/Station-Recipe-Reference.md)

## Occult research and organic production

Develop an independent six-stage occult research tree aboard the Magnum:

**Culture → Distillation → Manifestation → Binding → Infusion → Soulforge**

These purchases unlock capabilities rather than automatically teaching recipes. Physical pattern chips independently provide individual recipes. The production system includes 53 documented occult outputs across 21 pattern pools, with supernatural materials, equipment and ritual products.

Recover eligible spoiled organic materials, process biomass and sacrifice clones for harvested materials. Produce Corpse Starch and Dirty Corpse Starch through distinct ration lines, and develop more advanced occult products through increasingly specialized ingredients and capabilities.

[Occult research and production](wiki/Occult-Research-and-Production.md) · [Conditional recipe reference](wiki/Conditional-Recipe-Reference.md)

## The Magnum as a combat-support ship

### Ship Weapons

Fit gun, missile or laser mounts and call down fire support from the raid HUD. Different mounts cover different target areas. Upgrade sustained fire, salvo size and support reserves. Strikes are marked before impact and can harm friendly units, including your operative.

### Drop Support

Call in supplies or reinforcements during raids. Supply Pod upgrades expand ammunition types and quantities, medical supplies and provisions.

The Mercenary Pod begins with one clone Guardsman; capacity upgrades increase the squad to two or three. Imperial technology unlocks increasingly specialized formations, from PDF and Cadians through Skitarii, Sororitas and Grey Knights to Golden Paladins. Choose from purchased rosters instead of losing earlier options. Supplies and troops share a drop reserve; ship weapons have a separate reserve.

### Security Intrusion

The Comms Node provides separate research paths for Security Intrusion, Entrance Override and Extraction Override on **non-story missions**. Random-site, entrance and extraction turrets are independently upgradeable through Ballistic, Flamer, Beamer, Arc and Lance variants. Each selected location deploys its highest purchased turret type.

### Overdrive

Adjust interplanetary travel speed from ×1.0 to ×2.0. Faster travel generates engine heat, which must dissipate after arrival before another departure. Supported competing travel mods take precedence.

[Ship support and upgrade trees](wiki/Magnum-Ship-Support.md) · [Security Intrusion](wiki/Security-Intrusion.md) · [System map and Overdrive](wiki/System-Map-and-Overdrive.md)

## Locations and exploration

The mod adds Imperial, Chaos and industrial locations across the Solar System. They have distinct owners, trade inventories, production roles and missions. Important examples include:

- **Earth and Luna:** the Golden Throne, Imperial ration production and contestable water, provisioning and reclamation facilities.
- **Venus:** Havoc, the Neith Seed Vault and other industrial and campaign installations.
- **Mars and Phobos:** Foundry Primaris, mining and fabrication sites, Imperial military installations and Chaos positions.
- **Titan:** the Grey Knights' Fortress-Monastery, Broadsword Station and Black Meridian.
- **Beyond Saturn:** sixteen Starless March outpost locations grouped into four travel stops — Ashmouth, Slag Vigil, Bleached Mast and Blue Ruin — with four locations at each.

Custom locations are retained in the current source, while regional installations use existing travel destinations where appropriate instead of requiring a separate orbital approach for every mission site.

Imperial and Chaos raids have faction-themed surfaces, room dressing, expanded room variants, wider branching corridors and machinery where supported by native layouts. Imperial sites contain clean and spoiled rations as raid loot. Later campaign missions request field crafting facilities on intermediate service decks where valid native machines and placement are available; they remain contested combat areas. Peaceful station visits have location-specific trade and stash access.

[Stations and factions](wiki/Stations-and-Factions.md) · [Grouped travel stops and custom world models](wiki/System-Map-and-Overdrive.md) · [Interior features](wiki/Rooms-and-Configuration.md) · [Art and screenshots](docs/crafting/DELIVERABLES.md)

## Player interfaces and configuration

- **Quest Tracker:** a default-enabled **QUESTS** tab on the right side of the space HUD or spacecraft screen, accessible without buying a ship upgrade. Browse native and custom story quests, dependencies, alternate paths, objectives, activation requirements and rewards. The tracker distinguishes actual mission offers from locked or unresolved conditions and provides an API for other mods.
- **Crafting Map:** open the left-side tab in Production or its recipe picker to browse the installed recipe graph. Search, pan, zoom and inspect upstream ingredients, alternative producers, downstream consumers, required patterns and research. Unknown quantities and script-only dependencies are not invented.
- **Raid support drawer:** select available ship strikes, supplies and troop drops, inspect remaining uses and confirm a target or landing zone.
- **Mod Configuration Menu (optional):** configure supported weapons, armor, items, recipes, room systems, interface options and drop settings. The current source provides direct-value editors and station material color selectors rather than exposing only global balance multipliers.

[Quest tracker and crafting map](wiki/Quest-Tracker-and-Crafting-Map.md) · [MCM configuration](docs/IMPERIUM_MCM_SETTINGS.md) · [Quest tracker API](QUEST_TRACKER_DESIGN.md)

## Installation and documentation

Subscribe to [Imperium Reforged on Steam Workshop](https://steamcommunity.com/sharedfiles/filedetails/?id=3754620214) to install the distributed mod. Mod Configuration Menu is optional; use it for in-game configuration. For manual installation, keep the matching runtime files together and follow the [package instructions](package/README.md). Back up campaign saves before testing development builds.

**Repository status:** this overview describes the implemented development source as of assembly version **1.1.23.0**. The Workshop package and GitHub release archives may lag behind `main`; this is not a claim that every feature has been published or fully playtested. The latest availability, compatibility and verification details belong in the release notes, not the feature catalog.

- [Player wiki and full content index](wiki/Home.md)
- [Getting started](wiki/Getting-Started.md)
- [Equipment, economy and entity balance evaluation](wiki/Balance-Evaluation.md)
- [Release status and recent changes](wiki/Recent-Changes.md) · [Patch-note archive](docs/releases) · [GitHub releases](https://github.com/mrcalzon02/ImperiumOfMan/releases)
- [Historical build and verification notes from the previous README](https://github.com/mrcalzon02/ImperiumOfMan/blob/5e1bda1e3e486ed24ef88c9bbd912694a8755ccc/README.md)
- [Source code](src) · [License](LICENSE.md) · [Asset inclusion](ASSET_INCLUSION.md)

Imperium Reforged is an unofficial fan project, not affiliated with or endorsed by Games Workshop or the developers of Quasimorph.
