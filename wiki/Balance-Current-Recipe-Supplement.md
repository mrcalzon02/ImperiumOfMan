# Current-source recipe supplement — balance screening

[Overall balance evaluation](https://github.com/mrcalzon02/ImperiumOfMan/wiki/Balance-Evaluation). Current development baseline ee41686f2513effa9feb7682aed800deb04ae3d0; the existing 751 historical recipe rows are older than these definitions. The following supplement records current occult changes, their declared effective counts, conditional registration, chip acquisition and economic risks. It is not a complete effective native/modded receipt dump.

## Clone vat (Culture I)
Native component production requires a separate targeted Imperial TL1 pattern from Neith Vault or contract rewards; knowledge and research capability are both required. Exact output one per order, not the ordinary doubled helper.
|Component|Biomass input|Hours per unit|Evaluation|
|---|---:|---:|---|
| Human Flesh (`human_meat`) | 9 | 4 | 9 biomass paid, return 8 biomass plus water consumed; verify no output bonus reverses loss |
| Human Skin (`human_skin`) | 3 | 3 | Check conversion, native price and salvage; ingredient/loot substitution |
| Human Arm (`human_hand`) | 5 | 5 | Check conversion, native price and salvage; ingredient/loot substitution |
| Human Leg (`human_leg`) | 6 | 5 | Check conversion, native price and salvage; ingredient/loot substitution |
| Human Skull (`human_skull`) | 5 | 5 | Check conversion, native price and salvage; ingredient/loot substitution |
| Human Rib (`human_rib`) | 3 | 3 | Check conversion, native price and salvage; ingredient/loot substitution |
| Dog Meat (`dog_meat`) | 3 | 3 | Check conversion, native price and salvage; ingredient/loot substitution |
| Spider Flesh (`spider_meat`) | 3 | 3 | Check conversion, native price and salvage; ingredient/loot substitution |
| Spider Claw (`spider_claw`) | 4 | 4 | Check conversion, native price and salvage; ingredient/loot substitution |
| Spider Joint (`spider_joint`) | 4 | 4 | Check conversion, native price and salvage; ingredient/loot substitution |

[source](https://github.com/mrcalzon02/ImperiumOfMan/blob/ee41686f2513effa9feb7682aed800deb04ae3d0/src/Plugin.OccultCloneVat.cs)

## Regional ammunition and equipment materials
The material constructors specify price, order hours, output batch, then direct inputs. Each regional material and final ammunition needs a learned pattern. Final ammo output is 12, and the declared finish hours are normally 3 unless explicitly overridden. Existing native or third-party output ownership can suppress registration; fallback recipes are not necessarily available simultaneously. Keep the native ammo damage/status behavior as the comparator: changes principally affect access, recursive ingredient cost and production throughput.

### Regional ammunition stock
|Output|Donor|Price|Batch|Hours|Hours/unit|Input counts per order|Evaluation|
|---|---|---:|---:|---:|---:|---|---|
| Combat Gavvakh Concentrate | `venus_guts` | 6 | 3 | 4 | 1.333 | new(NativeGavvakh, 1), new("venus_guts", 1) | Effective batch; compare upstream Q-material availability, sale value, recovery and rank gate |
| Hardened Living Cells | `quasi_venus_feather` | 8 | 4 | 4 | 1.000 | new(GannixConcentrate, 2), new("quasi_venus_feather", 1) | Effective batch; compare upstream Q-material availability, sale value, recovery and rank gate |
| Calcified Lunar Matrix | `moon_armor_plates` | 7 | 3 | 4 | 1.333 | new("moon_guts", 2), new("human_rib", 1), new(SufferingEssence, 1) | Effective batch; compare upstream Q-material availability, sale value, recovery and rank gate |
| Pain-bound Nail Blanks | `moon_weapon_parts` | 9 | 4 | 4 | 1.000 | new(DuggurMatrix, 2), new(NativeGavvakh, 1) | Effective batch; compare upstream Q-material availability, sale value, recovery and rank gate |
| Gannix Chitin Stock | `venus_melee_parts` | 7 | 3 | 4 | 1.333 | new("venus_melee_parts", 1), new(SufferingEssence, 1) | Effective batch; compare upstream Q-material availability, sale value, recovery and rank gate |
| Barbed Living Dart Blanks | `quasi_venus_feather` | 9 | 4 | 4 | 1.000 | new(GannixChitin, 2), new("quasi_venus_feather", 1) | Effective batch; compare upstream Q-material availability, sale value, recovery and rank gate |
| Resonant Mercury Substrate | `mercury_glass` | 8 | 3 | 5 | 1.667 | new("mercury_glass", 1), new("mercury_scales", 1), new(SufferingEssence, 1) | Effective batch; compare upstream Q-material availability, sale value, recovery and rank gate |
| Resonant Cell Stock | `mercury_scales` | 10 | 4 | 4 | 1.000 | new(ShartamakhumSubstrate, 2), new(NativeGavvakh, 1) | Effective batch; compare upstream Q-material availability, sale value, recovery and rank gate |
| Eannis Concentrate | `mars_skin` | 9 | 3 | 5 | 1.667 | new("mars_skin", 1), new(NativeGavvakh, 1) | Effective batch; compare upstream Q-material availability, sale value, recovery and rank gate |
| Contained Redfire Stock | `mars_gear` | 11 | 4 | 4 | 1.000 | new(UrConcentrate, 2), new("mars_gear", 1) | Effective batch; compare upstream Q-material availability, sale value, recovery and rank gate |
| Flauros Spore Culture | `jupiter_mushrooms` | 8 | 3 | 5 | 1.667 | new("jupiter_mushrooms", 1), new("jupiter_guts", 1), new(NativeGavvakh, 1) | Effective batch; compare upstream Q-material availability, sale value, recovery and rank gate |
| Viable Brood Substrate | `jupiter_grass` | 10 | 4 | 4 | 1.000 | new(FlaurosCulture, 2), new("jupiter_grass", 1) | Effective batch; compare upstream Q-material availability, sale value, recovery and rank gate |

[source](https://github.com/mrcalzon02/ImperiumOfMan/blob/ee41686f2513effa9feb7682aed800deb04ae3d0/src/Plugin.OccultRegionalAmmo.cs)

### Occult equipment stock
|Output|Donor|Price|Batch|Hours|Hours/unit|Input counts per order|Evaluation|
|---|---|---:|---:|---:|---:|---|---|
| Agga Ocular Focus | `demonic_eye` | 9 | 2 | 5 | 2.500 | new("demonic_eye", 1), new(SufferingEssence, 1) | Effective batch; compare upstream Q-material availability, sale value, recovery and rank gate |
| Gannix Living Weave | `quasi_venus_rags` | 8 | 3 | 5 | 1.667 | new("quasi_venus_rags", 1), new("quasi_venus_feather", 1), new(NativeGavvakh, 1) | Effective batch; compare upstream Q-material availability, sale value, recovery and rank gate |
| Ron Blood Concentrate | `ron_blood` | 8 | 3 | 4 | 1.333 | new("ron_blood", 2), new(SufferingEssence, 1) | Effective batch; compare upstream Q-material availability, sale value, recovery and rank gate |
| Ron Binding Weave | `ron_tentacle` | 10 | 2 | 5 | 2.500 | new("ron_tentacle", 1), new(RonBloodConcentrate, 1) | Effective batch; compare upstream Q-material availability, sale value, recovery and rank gate |
| Scrivnus Relic Core | `demonic_eye` | 12 | 2 | 6 | 3.000 | new(AggaOcularFocus, 1), new("human_rib", 1), new(SufferingEssence, 1) | Effective batch; compare upstream Q-material availability, sale value, recovery and rank gate |
| Ur Living Forge Lattice | `mars_gear` | 12 | 2 | 6 | 3.000 | new("mars_gear", 1), new("mars_skin", 1), new(NativeGavvakh, 1) | Effective batch; compare upstream Q-material availability, sale value, recovery and rank gate |
| Cattaram Crystal Core | `cattaram_stone` | 12 | 2 | 6 | 3.000 | new("cattaram_stone", 1), new(SufferingEssence, 1) | Effective batch; compare upstream Q-material availability, sale value, recovery and rank gate |

[source](https://github.com/mrcalzon02/ImperiumOfMan/blob/ee41686f2513effa9feb7682aed800deb04ae3d0/src/Plugin.OccultEquipmentMaterials.cs)

|Final ammo|Faction/rank|Assessment|
|---|---|---|
|Igvas|Tezctlan, III/TL3|Gavvakh concentrate + hardened cells; native ammo comparison per shot and status|
|Nails of Pain|Chaos, IV/TL4|Lunar matrix and nail blanks; organic inputs, recursive time and injury pressure|
|Angerlings|Xiomara, III/TL3|Chitin and living darts; verify independent pattern access|
|Elerium|Chaos, III/TL3|Resonant mercury substrate/cell, longer finish; compare energy cost|
|Eannis Redfire|Shedu, V/TL5|Ur concentrate/redfire stock; compare fire/status and native gas cost|
|Flies|Chaos, V/TL5|Flauros culture/brood stock; compare native projectile use and regional inputs|

## Updated occult declarations
The following source calls show output, capability variable, hours, batch and inputs in that order. Variables and fallback helpers are deliberately retained instead of inventing resolved ingredient IDs. Per-unit time is calculated only when the two numeric fields are explicit. For each row, validate separate learned patterns, native/third-party precedence, recursive inputs, Q acquisition costs and upgraded output. Status/weapon/implant outputs additionally require same-role vanilla comparisons.
|Declaration (current source)|Direct h/unit|Risk screen|
|---|---:|---|
| `"demonic_eye", a, 5, 2, new(SufferingEssence, 2), OccultOrganicInput("human_skull", GlassStock)` | 2.5 | Organic cycle and scarcity; conditional registration |
| `"quasi_venus_rags", a, 4, 4, new(SufferingEssence, 1), OccultOrganicInput("human_skin", Biomass)` | 1 | Organic cycle and scarcity; conditional registration |
| `"venus_weapon_parts", a, 5, 2, new(NativeGavvakh, 1), OccultOrganicInput("human_hand", "weapon_parts")` | 2.5 | Organic cycle and scarcity; conditional registration |
| `"venus_melee_parts", a, 4, 4, new(SufferingEssence, 1), OccultOrganicInput("spider_claw", "rod_parts")` | 1 | Organic cycle and scarcity; conditional registration |
| `"quasi_venus_feather", a, 4, 4, new(SufferingEssence, 1), new(Textile, 1)` | 1 | Upstream resources and acquisition; conditional registration |
| `"venus_guts", a, 4, 4, new(SufferingEssence, 1), OccultOrganicInput("dog_meat", Biomass)` | 1 | Organic cycle and scarcity; conditional registration |
| `IgvasAmmo, a, 3, 12, new(NativeGavvakh, 1), new(ChemicalExtract, 1)` | 0.25 | Ammo/attack cost and damage/AP; conditional registration |
| `AngerlingsAmmo, a, 3, 12, new(NativeGavvakh, 1), new("rod_parts", 1)` | 0.25 | Ammo/attack cost and damage/AP; conditional registration |
| `"venus_armor_plates", a, 5, 2, new(NativeGavvakh, 1), OccultStockOr(GannixChitin, Sheet), new(Silicate, 1)` | 2.5 | Upstream resources and acquisition; conditional registration |
| `"mercury_glass", a, 5, 4, new(SufferingEssence, 1), new(GlassStock, 1), new(ReactiveMinerals, 1)` | 1.25 | Ammo/attack cost and damage/AP; conditional registration |
| `"mercury_rags", a, 4, 4, new(SufferingEssence, 1), new(Textile, 1)` | 1 | Upstream resources and acquisition; conditional registration |
| `"mercury_scales", a, 5, 4, new(SufferingEssence, 1), OccultOrganicInput("spider_joint", Plate)` | 1.25 | Organic cycle and scarcity; conditional registration |
| `"mercury_guts", a, 4, 4, new(SufferingEssence, 1), OccultOrganicInput("spider_meat", Biomass)` | 1 | Organic cycle and scarcity; conditional registration |
| `EleriumAmmo, a, 4, 12, new(NativeGavvakh, 1), new("mercury_glass", 1), new(CellStock, 1)` | 0.3333333333333333 | Ammo/attack cost and damage/AP; conditional registration |
| `"bone_knife", a, 8, 2, new("human_rib", 1), new("venus_melee_parts", 1), OccultStockOr(GannixChitin, Liner)` | 4 | Organic cycle and scarcity; conditional registration |
| `"venus_quasi_pistol_1", a, 10, 2, new("venus_weapon_parts", 1), new("mercury_glass", 1), OccultStockOr(GannixLivingCell, Fittings)` | 5 | Ammo/attack cost and damage/AP; conditional registration |
| `"moon_guts", b, 4, 4, new(SufferingEssence, 1), OccultOrganicInput("human_meat", Biomass)` | 1 | Organic cycle and scarcity; conditional registration |
| `"moon_armor_plates", b, 5, 4, new(SufferingEssence, 1), OccultOrganicInput("human_leg", Plate)` | 1.25 | Organic cycle and scarcity; conditional registration |
| `"moon_weapon_parts", b, 5, 4, new(SufferingEssence, 1), OccultOrganicInput("human_rib", "weapon_parts")` | 1.25 | Organic cycle and scarcity; conditional registration |
| `NailsOfPainAmmo, b, 3, 12, new(NativeGavvakh, 1), new("rod_parts", 1)` | 0.25 | Ammo/attack cost and damage/AP; conditional registration |
| `"moon_mace_1", b, 10, 2, new("moon_weapon_parts", 1), new("moon_armor_plates", 1), OccultStockOr(DuggurMatrix, "rod_parts")` | 5 | Ammo/attack cost and damage/AP; conditional registration |
| `"ron_blood", b, 4, 4, new(SufferingEssence, 1), new("water_bottle_1", 1)` | 1 | Upstream resources and acquisition; conditional registration |
| `"ron_tentacle", b, 5, 4, new(SufferingEssence, 1), OccultOrganicInput("spider_meat", Biomass), new(Textile, 1)` | 1.25 | Organic cycle and scarcity; conditional registration |
| `"quasi_ron_medicine_1", b, 5, 2, OccultStockOr(RonBloodConcentrate, "ron_blood", 2), new(ChemicalExtract, 1)` | 2.5 | Upstream resources and acquisition; conditional registration |
| `"ron_mask_1", b, 8, 2, new("ron_tentacle", 1), OccultStockOr(RonBindingWeave, Liner), new("lens", 1)` | 4 | Upstream resources and acquisition; conditional registration |
| `"skrivnus_knife", b, 10, 2, new("human_rib", 1), new(SufferingEssence, 1), OccultStockOr(ScrivnusRelicCore, Metal)` | 5 | Organic cycle and scarcity; conditional registration |
| `"mars_skin", c, 5, 4, new(NativeGavvakh, 1), OccultOrganicInput("human_skin", Biomass), new(PolymerStock, 1)` | 1.25 | Organic cycle and scarcity; conditional registration |
| `"mars_gear", c, 5, 4, new(NativeGavvakh, 1), new(Fittings, 1), new(Sheet, 1)` | 1.25 | Upstream resources and acquisition; conditional registration |
| `EannisAmmo, c, 4, 12, new(NativeGavvakh, 1), new(OrganicOil, 1)` | 0.3333333333333333 | Ammo/attack cost and damage/AP; conditional registration |
| `"cattaram_geode", c, 6, 4, new(SufferingEssence, 1), new(Silicate, 1), new(ReactiveMinerals, 1)` | 1.5 | Ammo/attack cost and damage/AP; conditional registration |
| `"cattaram_stone", c, 5, 2, new("cattaram_geode", 1), new(NativeGavvakh, 1)` | 2.5 | Upstream resources and acquisition; conditional registration |
| `"cattaram_mine", c, 5, 2, OccultStockOr(CattaramCrystalCore, "cattaram_geode"), new("explosives", 1), new(Fittings, 1)` | 2.5 | Ammo/attack cost and damage/AP; conditional registration |
| `"jupiter_mushrooms", c, 5, 4, new(NativeGavvakh, 1), new(Biomass, 1), new("water_bottle_1", 1)` | 1.25 | Organic cycle and scarcity; conditional registration |
| `"jupiter_grass", c, 5, 4, new(NativeGavvakh, 1), new(Biomass, 1), new(Textile, 1)` | 1.25 | Organic cycle and scarcity; conditional registration |
| `"jupiter_guts", c, 5, 4, new(SufferingEssence, 1), OccultOrganicInput("dog_meat", Biomass), new("jupiter_mushrooms", 1)` | 1.25 | Organic cycle and scarcity; conditional registration |
| `FlaurosAmmo, c, 4, 12, new("jupiter_mushrooms", 1), new("tin", 1), new("gas_ammo", 1)` | 0.3333333333333333 | Ammo/attack cost and damage/AP; conditional registration |
| `"spore_mine", c, 6, 2, OccultStockOr(FlaurosBrood, "jupiter_mushrooms"), new("explosives", 1), new(PolymerStock, 1)` | 3 | Ammo/attack cost and damage/AP; conditional registration |
| `"mars_cyborg_" + part, d, 10, 2, new("mars_gear", 1), new("mars_skin", 1), OccultStockOr(UrForgeLattice, ServoCartridge)` | 5 | Socket/ability stacking and Q penalty; conditional registration |
| `"warp_armor", OccultRankSix, 12, 2, new("venus_armor_plates", 2), OccultStockOr(GannixLivingWeave, NativeGavvakh), new(SterileScaffold, 1)` | 6 | Socket/ability stacking and Q penalty; conditional registration |
| `"steadfast_heart", OccultRankSix, 12, 2, OccultStockOr(GannixLivingWeave, "quasi_venus_rags", 2), new(SufferingEssence, 2), new(SterileScaffold, 1)` | 6 | Socket/ability stacking and Q penalty; conditional registration |
| `"blood_dance", OccultRankSix, 12, 2, OccultStockOr(GannixLivingWeave, "quasi_venus_rags", 2), new("ron_blood", 1), new(SterileScaffold, 1)` | 6 | Socket/ability stacking and Q penalty; conditional registration |
| `"stunning_stride", OccultRankSix, 12, 2, new("venus_weapon_parts", 2), new("quasi_venus_rags", 1), new(ServoCartridge, 1)` | 6 | Socket/ability stacking and Q penalty; conditional registration |
| `"quasi_repair_kit", e, 10, 2, new(SufferingEssence, 2), OccultStockOr(CattaramCrystalCore, "cattaram_stone"), new(ForgeEmber, 1)` | 5 | Upstream resources and acquisition; conditional registration |
| `"impaler", e, 16, 2, new("moon_weapon_parts", 2), OccultStockOr(DuggurMatrix, "human_rib", 2), new(ForgeEmber, 1)` | 8 | Organic cycle and scarcity; conditional registration |

[source](https://github.com/mrcalzon02/ImperiumOfMan/blob/ee41686f2513effa9feb7682aed800deb04ae3d0/src/Plugin.OccultRecipes.cs)

**Limitations:** This supplement captures new vat and regional declarations and changed occult calls, not every change since the historical source map. Station quantities and native recipe values still need resolved runtime records; duplicate output IDs and conditional fallback must be deduplicated at runtime.
