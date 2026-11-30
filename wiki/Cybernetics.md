# Cybernetics


The cybernetics network adds 38 implants and ten replacement parts, plus station production for native implants, limbs, and mounted cyborg weapons. Manufacturers assemble complete batches and ship finished stock to their own depots. New items have manufacturer schematics for the Magnum. The four conditional manufacturers use the same ownership rules as their armories.

Three shared components tie the labs to the earlier industries. Winter Bay turns rods, treads, and recovered polymer into **servo cartridges**. Cathode Rampart assembles **implant controllers** from Boethius electronics and High Ares Post wiring. Sundog makes **sterile scaffolds** from farm biomass, Paragon dressings, and recovered polymer. Civil Resistance has its own salvage routes through Rogue City and Tesla Ring. Tezctlan and the conditional quasi manufacturers draw on Venus carapace stock and Mars salvage as appropriate.

| Manufacturer | New implants and tech | Workshop → receiving depot |
|---|---|---|
| AnCom | Recon Optic 3, Quickfeed Sleeve 5 | Discovery → HIS Unveiled |
| SBN | Survey Pulse 4, Signal Isolator 6 | Skylab → Humankind's Hope Citadel |
| RealWare | Braced Shoulder 3, Siege Lattice 7 | Cronus → HIS Ares |
| Tianming | Disc Counterweight 3, Pulse Governor 6 | LaCE → Oracle Bastion |
| Dilthey | Acoustic Dampener 2, Static Coil 6 | Fortuna → 0G TC |
| DaydreamChems | Detox Membrane 3, Trauma Injector 6 | Avicenna's Clinic → Moon Trade Center |
| PlanetBridge | Haul Assist 2, Route Ram 5 | Cryptoria → Alliance Arcology |
| Grasshopper | Soft Step 2, Courier Reflex 5 | Kyoko → Shepherd's Arc |
| Sunlight | Heat Sink 3, Cryo Stride 7 | DarkFlora → Ji-Stratagem |
| Franche-Comté | Patrol Ear 2, Riot Anchor 6 | Qi Helium-3 → Shu Center |
| Church of Revelation | Pilgrim Respirator 2, Signal Cantor 5 | Pine Gap → Deepsky |
| CoreWard | Worksite Brace 2, Worksite Radiator 5 | Rachmaninov-Energia → HIS Woodpecker |
| Civil Resistance | Scrap Guard 2, Defiance Pump 6 | Tesla Ring → Flat Obsidian |
| Unchained Belt | Boarder Joint 2, Holdfast Knee 5 | Schwerin → Hargeisa |
| Tezctlan | Carapace Seed 3, Spine Knot 6 | Oddibjord-3 → Feathered Temple |
| Xiomara Masks | Veil Tendon 3, Masked Optic 6 | Oddibjord-3 → Feathered Temple |
| Emeraldlight | Cold Vein 4, Prism Membrane 7 | Zeus Mk. III → Ji-Stratagem |
| Church Gannix | Shrine Lattice 3, Echo Pilgrim 6 | Gloria Terminal → Deepsky |
| Shedu Thousand | Forge Rib 4, Mars Tendon 7 | Red Tiangong → Gloria Terminal |

The new active implants have three charges each. Survey Pulse reveals nearby space, Static Coil discharges shock, Trauma Injector aids recovery and wound stabilization, and Signal Cantor emits a sonic pulse. Their passive counterparts trade combat, mobility, recovery, or carry capacity against effects such as weaker resistances, lower health, or higher Quasimorphosis. All use native anatomy and surgical eligibility.

Replacement parts include CoreWard Loadframe Feet, RealWare Bulwark Chest, Grasshopper Courier Leg and Flex Wrist, SBN Survey Cranium, Tianming Servo Knee, PlanetBridge Gantry Arm, Daydream Sterile Organ Pack, Resistance Salvage Wrist, and Shedu Mars Recoil Hand. Courier Leg, Gantry Arm, and Mars Recoil Hand replace linked anatomical slots. Bulwark Chest, Survey Cranium, Gantry Arm, and Mars Recoil Hand provide two implant sockets in the primary replacement slot.


## Specialist implants
Tissue Graft (DaydreamChems T6), Subdermal Underplate (Imperial T7), Detox Gland (Imperial T9), Tempestus Targeter (Imperial T6). Native anatomy and surgery eligibility apply. Read tooltips for benefits and tradeoffs.

---
[Home](https://github.com/mrcalzon02/ImperiumOfMan/wiki/Home) · Source: [development baseline](https://github.com/mrcalzon02/ImperiumOfMan/commit/8d05cf42e7d2fdf7d4fc53ad50298d176446a843) · [src/Plugin.CyberneticsCatalog.cs](https://github.com/mrcalzon02/ImperiumOfMan/blob/8d05cf42e7d2fdf7d4fc53ad50298d176446a843/src/Plugin.CyberneticsCatalog.cs) · [src/Plugin.SpecialistSupplies.cs](https://github.com/mrcalzon02/ImperiumOfMan/blob/8d05cf42e7d2fdf7d4fc53ad50298d176446a843/src/Plugin.SpecialistSupplies.cs)


## Individual balance audit (current source declarations)

[Overall evaluation](https://github.com/mrcalzon02/ImperiumOfMan/wiki/Balance-Evaluation). The following 48 new manufacturer implants/replacements are source-derived, not live game stats. Native passive bases are neural_jack or warp_armor (quasi); active and body-part donors are named. Base helper fabricates two per order and halves input counts rounded up. The ingredient column is an average per output for direct inputs, excluding upstream costs. Magnum recipes substitute twice the Quasi-samples input count in biomass before applying the ordinary halving/doubling helper; station inputs still use Quasi-samples. Modifier keys are literal engine keys: validate signs, stacking and applicability in-game. Native comparable effects and installed-build effective records remain to be exported. See [source catalog](https://github.com/mrcalzon02/ImperiumOfMan/blob/474c039b3054eda4a0573f34a224b9c34e0916f4/src/Plugin.CyberneticsCatalog.cs) and [registration](https://github.com/mrcalzon02/ImperiumOfMan/blob/474c039b3054eda4a0573f34a224b9c34e0916f4/src/Plugin.Cybernetics.cs).

| TL | Item | Slot/donor | Raw modifiers / ability parameters | Tradeoff / charges | Paid inputs per item (standard helper) | Direct h/item | Evaluation |
|---:|---|---|---|---|---|---:|---|
| 2 | CoreWard Worksite Brace | Slot Shoulder | melee_dmg_reduce 0.14; resist_fire 8 | resist_beam -6 | 0.5 × ServoCartridge; 0.5 × coarse_parts | 6 | Compare actual hit/crit/dodge rate to native equivalent; stack with clone perks |
| 2 | Dilthey Acoustic Dampener | Slot Head | fov_angle 0.2; resist_shock 10 | ranged_accuracy -0.05 | 0.5 × ImplantController; 0.5 × rubber | 6 | Compare actual hit/crit/dodge rate to native equivalent; stack with clone perks |
| 2 | Franche-Comté Patrol Ear | Slot Head | fov_angle 0.25; ranged_accuracy 0.05 | resist_shock -6 | 0.5 × ImplantController; 0.5 × lens | 6 | Compare actual hit/crit/dodge rate to native equivalent; stack with clone perks |
| 2 | Grasshopper Soft Step | Slot Feet | dodge_reduce 0.06 | resist_blunt -6 | 0.5 × ServoCartridge; 0.5 × rubber | 6 | Compare actual hit/crit/dodge rate to native equivalent; stack with clone perks |
| 2 | Pilgrim Respirator | Slot Chest | food_calories -0.2; resist_poison 8 | satiety -0.12 | 0.5 × SterileScaffold; 0.5 × rubber | 6 | Compare channel-specific effective HP or utility with native implant at same tier |
| 2 | PlanetBridge Haul Assist | Slot Shoulder | backpack_weight -0.16; resist_blunt 6 | resist_shock -8 | 0.5 × ServoCartridge; 0.5 × PolymerStock; 0.5 × rod_parts | 6 | Priority: test AP/cooldown or effective weight floors and combined modifiers |
| 2 | Resistance Scrap Guard | Slot Body | resist_pierce 10; resist_lacer 10 | max_health -8 | 0.5 × Plate; 0.5 × SterileScaffold | 6 | Compare effective survival and med use against native recovery implant |
| 2 | Unchained Boarder Joint | Slot Arm | melee_crit_chance 0.08; resist_lacer 8 | ranged_accuracy -0.1 | 0.5 × ServoCartridge; 0.5 × weapon_parts | 6 | Compare actual hit/crit/dodge rate to native equivalent; stack with clone perks |
| 3 | AnCom Recon Optic | Slot Head | los_reduce 2 | resist_shock -8 | 0.5 × ImplantController; 0.5 × lens | 7 | Compare channel-specific effective HP or utility with native implant at same tier |
| 3 | CoreWard Loadframe Feet | Donor cyborg_feet; 1 socket(s) | backpack_weight -0.08; resist_blunt 8 | max_health -5; resist_shock -8 | 0.5 × cyborg_feet; 0.5 × ServoCartridge; 0.5 × Plate | 7 | Priority: test AP/cooldown or effective weight floors and combined modifiers |
| 3 | Daydream Detox Membrane | Slot Stomach | resist_poison 18; wound_heal_chance 0.12 | resist_pierce -8 | 0.5 × SterileScaffold; 0.5 × Treatment | 7 | Compare effective survival and med use against native recovery implant |
| 3 | Gannix Shrine Lattice | Slot Body | wound_immune_poison 1; resist_poison 14 | qmorph 1 | 0.5 × venus_armor_plates; 0.5 × quasi_venus_rags | 7 | Priority: immunity may eliminate native environmental/status counterplay |
| 3 | RealWare Braced Shoulder | Slot Shoulder | resist_blunt 10; resist_pierce 8 | dodge_reduce -0.04 | 0.5 × ServoCartridge; 0.5 × Plate | 7 | Compare actual hit/crit/dodge rate to native equivalent; stack with clone perks |
| 3 | Resistance Salvage Wrist | Donor cyborg_wrist; 1 socket(s) | resist_blunt 10 | max_health -4; ranged_accuracy -0.05 | 0.5 × ServoCartridge; 0.5 × Plate; 0.5 × weapon_parts | 7 | Compare actual hit/crit/dodge rate to native equivalent; stack with clone perks |
| 3 | Sunlight Heat Sink | Slot Chest | resist_beam 12; resist_fire 12 | resist_cold -10 | 0.5 × ImplantController; 0.5 × glass; 0.5 × Plate | 7 | Compare channel-specific effective HP or utility with native implant at same tier |
| 3 | Tezctlan Carapace Seed | Slot Body | resist_blunt 12; resist_lacer 12 | qmorph 1 | 0.5 × venus_armor_plates; 0.5 × Biomass | 7 | Compare native quasi implant and ward/food Q suppression; ensure penalty remains meaningful |
| 3 | Tianming Disc Counterweight | Slot Arm | melee_throw_range 1; melee_dmg_reduce 0.12 | resist_shock -8 | 0.5 × ServoCartridge; 0.5 × armor_plates; 0.5 × rod_parts | 7 | Compare actual hit/crit/dodge rate to native equivalent; stack with clone perks |
| 3 | Xiomara Veil Tendon | Slot Feet | dodge_reduce 0.1; resist_cold 6 | qmorph 2 | 0.5 × quasi_venus_rags; 0.5 × Biomass | 7 | Compare native quasi implant and ward/food Q suppression; ensure penalty remains meaningful |
| 4 | Emeraldlight Cold Vein | Slot Chest | resist_cold 14; resist_shock 8 | qmorph 1 | 0.5 × quasi_venus_rags; 0.5 × capacitor_parts | 8 | Compare native quasi implant and ward/food Q suppression; ensure penalty remains meaningful |
| 4 | Grasshopper Flex Wrist | Donor cyborg_recreation_wrist; 1 socket(s) | ranged_accuracy 0.08 | max_health -5; resist_shock -8 | 0.5 × cyborg_recreation_wrist; 0.5 × ServoCartridge; 0.5 × ImplantController | 8 | Compare actual hit/crit/dodge rate to native equivalent; stack with clone perks |
| 4 | SBN Survey Pulse | Ability donor neural_sonar | ("IRadius", 10), ("ICooldown", 4) | Charges 3 | 0.5 × ImplantController; 0.5 × lens; 0.5 × capacitor_parts | 8 | Measure damage/recovery/scouting per activation, inherited native ability, cooldown and charge economy |
| 4 | Shedu Forge Rib | Slot Chest | resist_blunt 14; resist_fire 10 | qmorph 1 | 0.5 × mars_gear; 0.5 × mars_skin | 8 | Compare native quasi implant and ward/food Q suppression; ensure penalty remains meaningful |
| 5 | AnCom Quickfeed Sleeve | Slot Arm | reload_duration -1 | resist_pierce -8 | 0.5 × ServoCartridge; 0.5 × ImplantController; 0.5 × spring | 9 | Priority: test AP/cooldown or effective weight floors and combined modifiers |
| 5 | CoreWard Worksite Radiator | Slot Body | burn_immune 1; resist_fire 16 | resist_cold -12; resist_shock -8 | 0.5 × ServoCartridge; 0.5 × ImplantController; 0.5 × Plate | 9 | Priority: immunity may eliminate native environmental/status counterplay |
| 5 | Daydream Sterile Organ Pack | Donor cyborg_guts; 1 socket(s) | regen_efficacy 0.2; resist_poison 12 | max_health -5; resist_shock -10 | 0.5 × cyborg_guts; 0.5 × SterileScaffold; 0.5 × Treatment | 9 | Compare effective survival and med use against native recovery implant |
| 5 | Grasshopper Courier Leg | Donor cyborg_recreation_leg; 1 socket(s) | dodge_reduce 0.1 | max_health -5; resist_blunt -8 | 0.5 × cyborg_recreation_leg; 0.5 × ServoCartridge; 0.5 × rubber | 9 | Compare actual hit/crit/dodge rate to native equivalent; stack with clone perks |
| 5 | Grasshopper Courier Reflex | Slot Knee | dodge_reduce 0.05; sprint_accuracy_mult -0.2 | wound_chance_mult 0.1 | 0.5 × ServoCartridge; 0.5 × ImplantController; 0.5 × spring | 9 | Compare actual hit/crit/dodge rate to native equivalent; stack with clone perks |
| 5 | PlanetBridge Gantry Arm | Donor cyborg_hand; 2 socket(s) | backpack_weight -0.12; resist_blunt 8 | max_health -7; resist_shock -10 | 0.5 × cyborg_hand; 0.5 × ServoCartridge; 0.5 × metal_tread | 9 | Priority: test AP/cooldown or effective weight floors and combined modifiers |
| 5 | PlanetBridge Route Ram | Slot Thigh | items_weight -0.12; dodge_reduce 0.04 | resist_shock -8 | 0.5 × ServoCartridge; 0.5 × ImplantController; 0.5 × metal_tread | 9 | Priority: test AP/cooldown or effective weight floors and combined modifiers |
| 5 | Signal Cantor | Ability donor ultravoice | ("IRadius", 4), ("ICooldown", 4) | Charges 3 | 0.5 × ImplantController; 0.5 × communication_relay | 9 | Measure damage/recovery/scouting per activation, inherited native ability, cooldown and charge economy |
| 5 | Tianming Servo Knee | Donor cyborg_battle_knee; 1 socket(s) | throwback_immune 1; resist_blunt 8 | max_health -5; dodge_reduce -0.04 | 0.5 × cyborg_battle_knee; 0.5 × ServoCartridge; 0.5 × armor_plates | 9 | Priority: immunity may eliminate native environmental/status counterplay |
| 5 | Unchained Holdfast Knee | Slot Knee | throwback_immune 1; resist_pierce 10 | dodge_reduce -0.06 | 0.5 × ServoCartridge; 0.5 × metal_tread | 9 | Priority: immunity may eliminate native environmental/status counterplay |
| 6 | Daydream Trauma Injector | Ability donor med_auto_injector | ("IHealthRegen", 10), ("IDuration", 3), ("ICooldown", 4) | Charges 3 | 0.5 × SterileScaffold; 0.5 × ImplantController; 0.5 × Clinical | 10 | Measure damage/recovery/scouting per activation, inherited native ability, cooldown and charge economy |
| 6 | Dilthey Static Coil | Ability donor discharge_chamber | ("IRadius", 3), ("IMinDamage", 12), ("IMaxDamage", 44), ("ICooldown", 4) | Charges 3 | 0.5 × ImplantController; 0.5 × transformer; 0.5 × capacitor_parts | 10 | Measure damage/recovery/scouting per activation, inherited native ability, cooldown and charge economy |
| 6 | Franche-Comté Riot Anchor | Slot Thigh | throwback_immune 1; resist_blunt 10 | dodge_reduce -0.08 | 0.5 × ServoCartridge; 0.5 × HeavyPlate; 0.5 × ImplantController | 10 | Priority: immunity may eliminate native environmental/status counterplay |
| 6 | Gannix Echo Pilgrim | Slot Chest | income_pain -0.22; max_health 16 | qmorph 2 | 1 × Biomass; 0.5 × venus_armor_plates; 0.5 × rod_parts | 10 | Compare native quasi implant and ward/food Q suppression; ensure penalty remains meaningful |
| 6 | RealWare Bulwark Chest | Donor cyborg_battle_chest; 2 socket(s) | resist_blunt 12; resist_pierce 10 | max_health -8; dodge_reduce -0.06 | 0.5 × cyborg_battle_chest; 0.5 × HeavyPlate; 0.5 × ServoCartridge | 10 | Priority: two sockets plus built-in effect; compare base donor and all socket combinations |
| 6 | Resistance Defiance Pump | Slot Chest | max_health 18; income_pain -0.15 | food_calories 0.2 | 0.5 × ImplantController; 0.5 × SterileScaffold; 0.5 × wire | 10 | Compare effective survival and med use against native recovery implant |
| 6 | SBN Signal Isolator | Slot Body | implant_cooldown -5; resist_shock 12 | max_health -8 | 0.5 × ImplantController; 0.5 × transformer; 0.5 × SterileScaffold | 10 | Priority: test AP/cooldown or effective weight floors and combined modifiers |
| 6 | SBN Survey Cranium | Donor cyborg_head; 2 socket(s) | fov_angle 0.4; los_reduce 1 | max_health -8; resist_shock -12 | 0.5 × cyborg_head; 0.5 × ImplantController; 0.5 × lens | 10 | Priority: two sockets plus built-in effect; compare base donor and all socket combinations |
| 6 | Tezctlan Spine Knot | Slot Shoulder | crit_damage 0.2; resist_lacer 14 | qmorph 2 | 0.5 × venus_armor_plates; 0.5 × venus_weapon_parts; 0.5 × Biomass | 10 | Compare native quasi implant and ward/food Q suppression; ensure penalty remains meaningful |
| 6 | Tianming Pulse Governor | Slot Chest | implant_cooldown -6; resist_fire 10 | satiety -0.2 | 0.5 × ImplantController; 0.5 × capacitor_parts; 0.5 × SterileScaffold | 10 | Priority: test AP/cooldown or effective weight floors and combined modifiers |
| 6 | Xiomara Masked Optic | Slot Head | los_reduce 1; ranged_accuracy 0.1 | qmorph 2 | 0.5 × venus_armor_plates; 1 × Biomass | 10 | Compare native quasi implant and ward/food Q suppression; ensure penalty remains meaningful |
| 7 | Emeraldlight Prism Membrane | Slot Body | resist_beam 20; resist_cold 10 | qmorph 2 | 0.5 × venus_armor_plates; 0.5 × lens; 0.5 × Biomass | 11 | Compare native quasi implant and ward/food Q suppression; ensure penalty remains meaningful |
| 7 | RealWare Siege Lattice | Slot Body | resist_blunt 14; resist_pierce 14; resist_lacer 6 | max_health -12 | 0.5 × ServoCartridge; 0.5 × ceramite_plates; 0.5 × SterileScaffold | 11 | Compare effective survival and med use against native recovery implant |
| 7 | Shedu Mars Tendon | Slot Knee | dodge_reduce 0.1; throwback_immune 1 | qmorph 2 | 0.5 × mars_gear; 0.5 × mars_skin | 11 | Priority: immunity may eliminate native environmental/status counterplay |
| 7 | Sunlight Cryo Stride | Slot Feet | resist_cold 20; wound_immune_cold 1 | resist_fire -12 | 0.5 × ServoCartridge; 0.5 × ceramite_plates; 0.5 × SterileScaffold | 11 | Priority: immunity may eliminate native environmental/status counterplay |
| 8 | Shedu Mars Recoil Hand | Donor mars_cyborg_hand; 2 socket(s) | crit_damage 0.25 | max_health -10; qmorph 1 | 0.5 × mars_cyborg_hand; 0.5 × mars_gear; 0.5 × mars_skin | 12 | Priority: two sockets plus built-in effect; compare base donor and all socket combinations |

### Specialist supplements
|TL|Implant|Modifiers|Assessment|
|---:|---|---|---|
|6|Tissue Graft|health +12, wound heal chance +0.10, shock −6|Compare cyber_heart; health/recovery synergy with heavy armor|
|6|Tempestus Targeter|accuracy +0.10, scatter −0.10, shock −8|Compare native optics and aim perks; check stacked accuracy|
|7|Subdermal Underplate|blunt +10, pierce +14, laceration +8, shock −10|Compare reinforced_epidermis; test total armor resist stacking|
|9|Detox Gland|poison +18, poison status immunity, fire −8|Compare chemical_barrier; complete immunity can bypass encounter pressure|

**Priority combinations:** Quickfeed Sleeve + Servitor reload modifier; Haul Assist + Route Ram + Loadframe Feet + Gantry Arm + Elysian harness; Signal Isolator + Pulse Governor + active implants; Q-generating quasi implants + Aegis wards; two-socket replacements and immunity stacking. No runtime pass is claimed.
