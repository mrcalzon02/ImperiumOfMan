# Deployables


Imperial support patterns each contain one randomly selected Magnum recipe from a pool of conventional munitions, mines, battlefield devices, repair and recovery equipment, and native deployable allies. The table lists the possible recipes at each tier. The items retain their native models, ammunition families, and deployment behavior. Patterns enter Imperial chip stock at the listed tier and are stocked at the supplier. Existing workbench recipes and other factions' unlocks still apply. AnCom supplies the manufacturing patterns for medium cartridges and flechette shells, and the Imperium also trades finished rounds.

| Imperial tech | Supplier | New support stock and fabrication |
| --- | --- | --- |
| **1** | Phobos | Small rounds, nail bolts, makeshift cells, stun grenades, improvised fragmentation grenades, fragmentation mines, throwing knives, Automap, Quasi Sensor, human defibrillator and robot revival device. |
| **2** | Havoc | Ballistic turret, industrial robot, body parts and drill assembly, melee repair kit, standard BatteryCells, sawblades, police cartridges, shotgun slugs, improvised smoke and incendiaries. Havoc also stocks robot parts crates. |
| **3** | Luna | Fire turret, recreational robot, body parts and blade assembly, engineering repair kit, burst ammunition, Dilthey cells, Heavy rifle loads, standard fragmentation, high-explosive and toxic grenades. |
| **4** | Foundry Primaris | Energy turret, security robot, body parts and machine gun assembly, deployable cover, firearm and technical repair kits, standard rifle ammunition, expanding small rounds, smoke and thermal grenades. |
| **5** | Broadsword Station | Security drone, standard rockets, gas trade stock, Cold cartridges and explosive shotgun shells. Gas production is a shared material foundation and is omitted from new chip rolls. |
| **6** | Golden Throne | Armor repair, nanoinjector, Plasma rifle rounds, Heavy flak, poisoned sawblades, frost and toxic gas grenades, and nanorobot grenades. |
| **7** | Foundry Primaris | Incendiary rockets and Heavy rounds, Dragon shotgun shells, and Hellfire Grenades. |
| **8** | Golden Throne | Deployable energy barrier and armor-piercing rifle rounds. |
| **9** | Phobos | Frost Grenades, Toxic ammunition and poison rockets. |
| **10** | Titan Fortress-Monastery | Nuclear rocket ammunition and its manufacture pattern. |
| **11** | Golden Throne | Forward stock of energy turrets, energy barriers, security robots, drones and technical repair kits alongside Golden Paladin requisitions. Earlier support patterns and manufacturing remain available. |

Havoc builds ballistic turrets and industrial robots at Tech 2. Luna builds fire turrets and recreational robots at Tech 3. Foundry Primaris builds energy turrets and security robots at Tech 4. Broadsword produces drones at Tech 5, and the Golden Throne produces energy barriers at Tech 8. The factories operate under Imperial ownership at the required tech and draw from the component network below.


## Factories

CoreWard and SBN share two component lines with the deployable factories. RealWare's Clotho refines Lumina ore and presses inserts. Arcadis Terminal stamps fittings from the refined metal, and Mammoth reclaims polymer from scrap plastic. Sampo Quern turns the inserts, fittings, and polymer into Automata Chassis. On the electronics side, precious metals from Origin can feed Polaris's electrical freight. Cathode Rampart assembles twelve Automata Logic Cores from two circuit boards, two microelectronics parts, one capacitor, and one sealed cell in 84 base hours. AI modules are downstream products of controllers, so manufacturing a controller does not consume an AI module. The finished chassis and controllers ship to the assembly stations below through normal trade.

| Manufacturer and factory | Tech | Deployable | Receiving station |
|---|---:|---|---|
| RealWare · Arcadis Terminal | 2 | Ballistic turret | HIS Ares |
| Grasshopper · Canaan | 3 | Fire turret, with gas ammunition from Jinxing | Escher |
| SBN · Skylab | 4 | Energy turret | Humankind's Hope |
| SBN · Skylab | 5 | **Arc Sentry**, short-range shock turret | Humankind's Hope |
| RealWare · Arcadis Terminal | 6 | **Lance Sentry**, long-range beam turret with a recharge between shots | HIS Ares |
| CoreWard · Rachmaninoff | 2 | Industrial droid | HIS Woodpecker |
| CoreWard · Rachmaninoff | 4 | **Borehand Industrial Droid**, reinforced melee follower with a built-in drill | HIS Woodpecker |
| Grasshopper · Kyoko | 3 | Recreational droid | Shepherd's Arc |
| Grasshopper · Kyoko | 4 | **Concierge Pleasure Droid**, quick escort with a shock wand | Shepherd's Arc |
| RealWare · Arcadis Terminal | 4 | Security droid, with reinforced plates from HIS Ares | HIS Ares |
| PlanetBridge · Alliance Arcology | 3 | **Mule Cargo Drone**, ground follower with a loading fork for melee | Winter Bay |
| PlanetBridge · Alliance Arcology | 5 | Security drone | Cryptoria |
| PlanetBridge · Alliance Arcology | 6 | **Survey Drone**, flying scout with extended sight and a light pulse carbine | Cryptoria |

Each factory waits for a complete batch and assembles four packages. Native freight retains three units and supplies the listed depots from available stock. Depots issue the units gradually. Each new variant also has a manufacturer-specific Magnum schematic at the listed tech. Sampo Quern and Alliance Arcology make separate robot parts crates and schedule individual deployable orders under their original owners. Old saves can still finish any automatic multi-product robot batch already underway.

#### Variant sprite prompts

The built-in image generator used a shared brief for a single transparent, centered, three-quarter inventory object in chunky 16-bit sci-fi pixel art, readable at 48 pixels, with one strong accent and no text, border, cast shadow, or environment. Each object has separate inventory, floor, and shadow sprites. Deployed units use the existing animated chassis.

| Variant | Subject prompt |
|---|---|
| Arc Sentry | Low square foldout sentry with copper half-ring electrodes around a short cyan emitter, navy ceramic housing, and three squat stabilizer feet |
| Lance Sentry | Tall folding tripod sentry with one long amber laser lance, a cream ceramic heat sink, graphite mount, and asymmetric scope |
| Mule Cargo Drone | Amber ground-skimming cargo drone with a pale rectangular casing and two prominent forward fork tines |
| Survey Drone | Compact flying drone with four folding winglets, a broad blue optical sensor, off-white fuselage, and dark blue joints |
| Borehand Industrial Droid | Folded industrial droid with thick orange shoulders, telescoping legs, and a large silver drill cone |
| Concierge Pleasure Droid | Folded pleasure droid with a rounded burgundy and ivory shell, dark oval face plate, and short docked shock wand |



---
[Home](https://github.com/mrcalzon02/ImperiumOfMan/wiki/Home) · Source: [development baseline](https://github.com/mrcalzon02/ImperiumOfMan/commit/8d05cf42e7d2fdf7d4fc53ad50298d176446a843) · [src/Plugin.DeployableWorkshops.cs](https://github.com/mrcalzon02/ImperiumOfMan/blob/8d05cf42e7d2fdf7d4fc53ad50298d176446a843/src/Plugin.DeployableWorkshops.cs) · [src/Plugin.AutomataSupply.cs](https://github.com/mrcalzon02/ImperiumOfMan/blob/8d05cf42e7d2fdf7d4fc53ad50298d176446a843/src/Plugin.AutomataSupply.cs)
