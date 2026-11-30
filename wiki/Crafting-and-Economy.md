# Crafting and economy

Start with free shared recipes for four ore or four water bottles in three base hours. Open Ore Cargo for 12 ore, six silicate and six conductive scrap. Ordinary custom Magnum recipes halve ingredient counts (round up, minimum one) and double outputs. Native and occult orders have their own rules. Shared foundations require no recipe chip; equipment normally requires learned patterns.

## Material chains

Ore and bottled water are independent starting materials. Their orders consume production time without requiring any item, including a bottle, scrap, Cable, or Glass. Flesh is the gathered organic starting resource. All shared recipes below are granted when a new Magnum is created and when an existing save loads. Biomass and conductive scrap are now shared foundations.

| Output per order | Ingredients consumed | Base hours | Availability |
| --- | --- | --- | --- |
| 4 metal smelting feedstock (ore) | None | 3 | Shared starter recipe |
| 4 Water Bottles | None | 3 | Shared starter recipe |
| 4 refined metal stock | 2 ore | 6 | Shared starter recipe |
| 4 conductive scrap | 2 ore | 2 | Shared starter recipe |
| 2 Cable | 2 conductive scrap | 3 | Shared starter recipe |
| 4 silicate feedstock | 2 ore | 2 | Shared starter recipe |
| 4 basic Glass | 1 silicate feedstock | 2 | Shared starter recipe |
| 4 Industrial Glass | 2 silicate feedstock | 4 | Shared starter recipe |
| 8 raw vat biomass | 1 Piece of Flesh + 1 Water Bottle | 12 | Shared starter recipe |
| 4 raw cellulose pulp | 1 biomass + 1 Water Bottle | 2 | Shared starter recipe |
| 4 organic oil | 1 biomass | 3 | Shared starter recipe |
| 4 chemical extract | 1 biomass + 1 Water Bottle | 3 | Shared starter recipe |
| 4 reactive mineral fraction | 2 ore | 3 | Shared starter recipe |
| 4 carbon-rich mineral feedstock | 2 ore | 3 | Shared starter recipe |
| 4 Acid | 1 chemical extract + 1 reactive mineral + 1 Water Bottle | 3 | Shared starter recipe |
| 12 Gasoline / Gas fuel | 1 organic oil + 1 carbon feedstock + 1 chemical extract | 4 | Shared starter recipe |
| 4 reclaimed fiber | 2 raw pulp | 2 | Shared starter recipe |
| 4 moldable polymer stock | 1 organic oil + 1 chemical extract | 4 | Shared starter recipe |
| 4 Paper Towels | 1 raw pulp + 1 Water Bottle | 2 | Shared starter recipe |
| 4 Plastic | 1 organic oil + 1 chemical extract | 3 | Shared starter recipe |
| 4 Rubber | 1 polymer stock + 1 carbon feedstock | 3 | Shared starter recipe |

Glass and Industrial Glass are alternative products of silicate. The basic route produces four Glass from one silicate; industrial refining produces four Industrial Glass from two silicate and takes twice as long. Neither route needs pre-existing glass or cullet. Water feeds the existing biomass, tobacco, medical, and other water-consuming recipes; those recipes still require their other listed ingredients.

Recycling one sorted metal scrap recovers one ore, recycling one cullet recovers one silicate, and recycling one polymer scrap now recovers one moldable polymer stock. The optional Glass-to-cullet sorting order consumes two Glass for four cullet. With the larger fabrication batches, recycling and remaking goods can increase material quantities; the [balance diagnostic](https://github.com/mrcalzon02/ImperiumOfMan/blob/8d05cf42e7d2fdf7d4fc53ad50298d176446a843/diagnostics/RecipeCostBatchBalance.md#recycling-diagnostic) records this consequence. The new chemistry audit records the additional polymer recovery route; it does not claim a lossless or exploit-free economy.

The five new chemical/mineral fractions are abstract game materials. Their native outputs use the existing item IDs so other recipes can consume them directly. Ordinary mechanical and electrical recipes make four parts per order; explicit new ammunition recipes make twelve units, and finished medicine, repair, grenade, and cyborg orders make two. Sorbent preserves an existing native recipe exactly and gains a raw-material fallback only when that recipe is absent.

Finished support ammunition and cyborg components retain their established support-tier patterns. Three additional DaydreamChems catalogs offer medicine/splint recipes at tiers 2, 3, and 4 while preserving native starter, workbench, and other schematic access. Each chip still selects one recipe. [Complete source recipe map](https://github.com/mrcalzon02/ImperiumOfMan/blob/8d05cf42e7d2fdf7d4fc53ad50298d176446a843/docs/crafting/recipe-map.html)

Ore Cargo (`ore_cargo`) is a bulk source of the same raw materials. Its native container opening/disassembly action consumes each selected crate and yields twelve ore, six silicate feedstock, and six conductive scrap. All three outputs are guaranteed; the game splits stacks and handles inventory overflow through its usual item-placement path. The crate's native trade category, weight, stack capacity, and station-industry uses are retained. Existing unopened crates use the updated contents without adding items during save loading. No raw-material-to-Ore-Cargo repacking recipe is added.



## Manufacturing and freight

These tiers belong to the manufacturer named in each row. Finished base-game goods remain available through their native trade and loot sources. The new multi-step Magnum production orders require the corresponding schematic.

In 1.1.3, each custom Magnum recipe retains every ingredient type while its required quantities are halved, rounded up to whole items with a minimum of one. Each order produces twice its previous batch. Production times, recipe IDs, chip pools, and unlock requirements stay the same. Faction factory batches and existing native support recipes keep their own quantities. Existing queued orders retain the output and paid ingredients recorded when they were started. [Balance scope and examples](https://github.com/mrcalzon02/ImperiumOfMan/blob/8d05cf42e7d2fdf7d4fc53ad50298d176446a843/diagnostics/RecipeCostBatchBalance.md)

In 1.1.4, explicit raw-material and ordinary component recipes extend those rules. Biomass and conductor separation become shared foundations; newly generated ration and workshop chips no longer roll those already-known recipes. New support chips likewise omit shared gasoline production while retaining finished fuel in trade stock. Existing saved chip selections and learned IDs remain valid. Selected native Magnum ingredient lists now use the new chemical and component routes; other native support recipes remain native. [Chemistry scope and dependency audit](https://github.com/mrcalzon02/ImperiumOfMan/blob/8d05cf42e7d2fdf7d4fc53ad50298d176446a843/diagnostics/RawMaterialChemistryAudit.md)

The Magnum's raw vat biomass order consumes one Piece of Flesh (`human_meat`) and one Water Bottle (`water_bottle_1`) to produce eight biomass in 12 base hours. Sealed food cargo remains a finished trade good; it is not the feedstock for this order.

Player fabrication uses loose materials and prepared components. Packaged food, Biowaste Tanks, Research Stations, and Quasi-samples retain their role as valuable trade cargo. Station industries can still buy and process bulk cargo through their existing freight chains.

| Magnum recipe | Loose ingredients replacing trade cargo |
| --- | --- |
| Raw vat biomass | One Piece of Flesh and one Water Bottle yield eight biomass. |
| Harvested tobacco | One raw vat biomass and one Water Bottle yield eight harvested tobacco. |
| Sterile implant scaffold | One raw vat biomass replaces the Biowaste Tank; dressing and polymer stock remain required. |
| Tissue Graft | One raw vat biomass replaces the Biowaste Tank; clinical refill and medical glue remain required. |
| Aegis Ward | One microelectronics part and one lens replace the Research Station; fittings and textile remain required. |
| Golden Aegis Ward | Two microelectronics parts and one lens replace the two Research Stations; fittings, textile, and the Purity Seal remain required. |
| Six custom quasi implants using research samples | One raw vat biomass per former Quasi-samples item is required in the player recipe. Their other quasi materials remain required; faction laboratory orders still accept sample cargo. |

Explosives are a native crafting component and remain valid grenade ingredients. The same quantity reduction and doubled batches apply to custom rations, weapons, armor, ammunition, implants, and their component recipes.

| Source | Tech | Supplies, components and acquisition |
| --- | --- | --- |
| **Imperial and shared workshops** | 1 | The Magnum produces ore and bottled water using time alone. Ore feeds metal, conductors, silicate, reactive minerals, and carbon feedstock. Biomass separates into pulp, oil, and chemical extract. These foundations supply ordinary loose chemicals, materials, and mechanical/electrical parts. Scrap provides optional recovery routes. Shared recipes are available aboard the Magnum. Dedicated stations stock or produce established materials from the start. |
| **Luna and Neith** | 1 | Luna stocks biomass, vat ration base and wrappers. Havoc sends bulk water to Neith, which grows biomass for Luna's ration line and also stocks bottled water. Dirty Corpse Starch can appear in Luna raid salvage. The Magnum ration line makes clean Corpse Starch. |
| **Phobos** | 1 | Stocks silicate, cell stock, sealed cell assemblies and empty Las Clip housings. The schematic comes from standard Imperial chip rolls. |
| **AnCom · Akatsuki** | 1 | The cartridge schematic covers medium cartridges, sorted casings and payload modules. Akatsuki stocks the components. |
| **AnCom · Akatsuki** | 2 | The specialist shell schematic covers flechette shells, empty shell casings and flechette modules. Akatsuki adds the components to stock and salvage. |
| **DaydreamChems · Paragon** | 1 | The cigarette line uses harvested and prepared tobacco, filter stock, filters, boxes and loose cigarettes. The field medical line uses sterile dressing rolls, sealed treatment packs and prepacked dressing trays. The facility stocks cigarettes, field medkits and selected components. |
| **DaydreamChems · Avicenna's Clinic** | 2 | The clinical schematic teaches sealed clinical refills, sterile instrument trays, advanced medkits and surgical kits. The clinic stocks the finished kits and their specialty parts. |
| **RealWare · Clotho** | 1 | The protective armor pattern covers the four-piece RealWare set. Clotho also supplies metal stock, rolled plate, pressed inserts and liners. |
| **CoreWard · Rachmaninoff and PlanetBridge · Mammoth** | 1 | Rachmaninoff supplies ore and silicate. Mammoth supplies sorted metal, fiber, polymer, glass and conductive scrap. |
| **Terra and Mars freight network** | Campaign start | The six contestable facilities produce bulk water, ore cargo, biomass tanks, ration cargo, tools, and engineering and electrical parts. These are station inputs and freight goods. |



Use the live Crafting Map for accepted recipes and exact quantities.


## Historical recipe indexes
- [Magnum recipe reference](https://github.com/mrcalzon02/ImperiumOfMan/wiki/Magnum-Recipe-Reference)
- [Station manufacturing reference](https://github.com/mrcalzon02/ImperiumOfMan/wiki/Station-Recipe-Reference)
- [Conditional and occult recipe reference](https://github.com/mrcalzon02/ImperiumOfMan/wiki/Conditional-Recipe-Reference)

---
[Home](https://github.com/mrcalzon02/ImperiumOfMan/wiki/Home) · Source: [development baseline](https://github.com/mrcalzon02/ImperiumOfMan/commit/8d05cf42e7d2fdf7d4fc53ad50298d176446a843) · [src/Plugin.Industry.cs](https://github.com/mrcalzon02/ImperiumOfMan/blob/8d05cf42e7d2fdf7d4fc53ad50298d176446a843/src/Plugin.Industry.cs) · [src/Plugin.RawMaterialChemistry.cs](https://github.com/mrcalzon02/ImperiumOfMan/blob/8d05cf42e7d2fdf7d4fc53ad50298d176446a843/src/Plugin.RawMaterialChemistry.cs) · [src/Plugin.CraftingIndex.cs](https://github.com/mrcalzon02/ImperiumOfMan/blob/8d05cf42e7d2fdf7d4fc53ad50298d176446a843/src/Plugin.CraftingIndex.cs)
