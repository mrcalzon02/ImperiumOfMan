# Overall balance evaluation — 2026-11-30

**Scope:** development source [84196e9f47ce](https://github.com/mrcalzon02/ImperiumOfMan/commit/84196e9f47ce332c600273074fbdd5e16b88bbf0); public vanilla reference data. Static design/stat audit, not a matched installed-build benchmark. No gameplay definitions changed. Faction tech, item tech, recipe access and actual availability are separate axes. Vanilla and Chaos cap at TL10; Imperial TL11 is a deliberate extension. Compare TL11 against vanilla TL10.

## Executive judgment

The Imperial arsenal is not uniformly overpowered: basic guns frequently trade raw damage and magazine capacity for reach, weight or reload performance. Armor becomes increasingly specialized, then sharply stronger in selected resistances at TL10–11. The largest balance risks arise from logistics, action economy, renewable resource throughput, permanent allies and combined effects. A raw damage range is not damage per action. Preserve differentiated weapon roles and intentional low-cost crafting.

| Tech | Imperial evaluation | Chaos evaluation | Vanilla benchmark / pressure |
|---|---|---|---|
|1|PDF armor modest ballistic advantage; Lasgun low raw damage, long reach, quick reload; floor ration abundance|Fury knife and light armor; three-action Fury may punish early clones|AZ-96, Battue, early melee/worker entities|
|2|Cadian armor sensible intermediate protection|Shard pistol, Ritual Flak; Torment health and speed spike|Arbiter, early combat medic and mechmarine|
|3|Arbites, Valhallan, Steel Legion specialized; Long-Las and cheap Servitor backpack key outliers|Spawnbone melee burst and blunt-heavy Ribplate; Spawn|Bloodbath, Mantis M3 access near TL3–4, Warhead|
|4|Bolter access before fabrication TL5; exceptionally light Elysian carbine/harness|Bound Cleaver and Possessed armor; 178 HP Possessed|Cadet and Mantis M3; compare faction versus item tier|
|5|Krieg, Melta and Bolt Rifle diversify roles; free starter-resource compounding matters|Warp-Claw moderate raw damage; 4 AP Warp Talon severe tempo spike|Legend, conventional midgame guns|
|6|Hot-shot bursts consume scarce charge quickly; Scion armor and Targeter compound accuracy|Excruciator status pressure, shock-resistant Forge armor; Venomcrawler|Brigadier, mid-to-late ballistic and energy weapons|
|7|Galvanic long-range and Arc status roles; Skitarii strong shock specialist, weak ballistic coverage|Fleshmetal Projector high damage/shot but short range and tiny magazine; Obliterator|Carnage and Archangel; Scout of Hades|
|8|Sororitas protection and fire options strong; compare burn and repair costs|Harvester sustained burst limited by magazine; Soul Grinder high blunt/fire protection|Retribution item TL8 (faction access may begin TL7)|
|9|Xenos lightweight kit; Needle Pistol status role; implant stacking concern|Hellforged powered melee and Chaos resistance; Daemon Prince|Late faction elites; Warlord faction access near TL9|
|10|Paladin armor ballistic advantage; Psycannon/Nemesis specialized; Aegis suppression|Shadowbound anti-Chaos extreme, finale Shadowblade; Be'lakor scripted anchors|Warlord item TL10, Beast, endgame elites|
|11|Golden set incremental over Paladin, but combined effects need checking|No independent TL11 progression|Use vanilla TL10 ceiling; do not extrapolate nonexistent vanilla TL11|

## Priority findings

|Priority|Finding|Recommended action|
|---|---|---|
|P1|Servitor backpack at TL3: 0.01 kg, 65% content-weight discount, servo arm, -2 AP reload; vanilla TL7 Archangel has same discount, servo, -1 AP, 1.3 kg. Servitor has 9 versus 18 cells, but action economy is superior.|Measure minimum reload AP and stacking, compare carried mass per occupied cell, consider reducing reload advantage or moving exceptional function later.|
|P1|Elysian TL4 harness 70% discount, 0.22 kg and 8 cells; potentially stronger mass discount than late-game backpack despite small capacity.|Test dense ammunition and heavy loot; keep mobility role, avoid universally superior effective mass.|
|P1|Material cycle: 2 Glass → 4 cullet → 4 silicate → 16 Glass. Time cost exists, but 8× quantity multiplication.|Break unintended recycling amplification without reversing intentional cheaper manufacturing; test sale value, time and opportunity cost.|
|P1|Permanent per-raid security deployments and multiple ship support allies can bypass consumable attrition.|Measure allied damage, survival, loot attribution, cooldowns and replacement cost against vanilla consumable deployables.|
|P1|Early/mid Chaos enemies combine high HP and AP, especially Torment, Spawn, Possessed and Talon.|Test mixed packs, escape routes, AP/turn and damage-type counters before changing individual HP.|
|P2|TL10–11 armor resistance stacking; Paladin's advertised Chaos resistance is not explicitly present in its replaced resistance sheet.|Check runtime tooltip and effective resistance, ward behavior and overlapping pieces.|
|P2|Physical item-chip duplicate rates and Data Rack payout; occult gate interactions.|Measure unique knowledge per chip, opportunity costs and accidental bypasses.|
|P2|Food placed each generated Imperial floor, free ore/water and doubled batches reduce expedition scarcity.|Measure raid-to-raid resources and manufacture/sale cycles; preserve intended logistical accessibility.|
|P2|38 implants and 10 parts, specialist utility, class perks and multiple sockets.|Test additive/multiplicative stacking, AP floors, charge use and immunities. |

## Detailed appendices
- [Combat equipment: all weapons and armor sets](https://github.com/mrcalzon02/ImperiumOfMan/wiki/Balance-Combat-Equipment)
- [Utilities, item chips, recipes, economy and entities](https://github.com/mrcalzon02/ImperiumOfMan/wiki/Balance-Economy-and-Entities)
- [Current-source occult and clone-vat recipe supplement](https://github.com/mrcalzon02/ImperiumOfMan/wiki/Balance-Current-Recipe-Supplement)
- Existing [Magnum recipes](https://github.com/mrcalzon02/ImperiumOfMan/wiki/Magnum-Recipe-Reference), [station recipes](https://github.com/mrcalzon02/ImperiumOfMan/wiki/Station-Recipe-Reference), [conditional recipes](https://github.com/mrcalzon02/ImperiumOfMan/wiki/Conditional-Recipe-Reference), [utilities](https://github.com/mrcalzon02/ImperiumOfMan/wiki/Utilities-and-Ammunition), [cybernetics](https://github.com/mrcalzon02/ImperiumOfMan/wiki/Cybernetics), [deployables](https://github.com/mrcalzon02/ImperiumOfMan/wiki/Deployables), [manufacturers](https://github.com/mrcalzon02/ImperiumOfMan/wiki/Manufacturers-and-Freight), [campaigns](https://github.com/mrcalzon02/ImperiumOfMan/wiki/Quest-Campaigns), [Heresy](https://github.com/mrcalzon02/ImperiumOfMan/wiki/Heresy-Campaign-Preview), [security](https://github.com/mrcalzon02/ImperiumOfMan/wiki/Security-Intrusion), [ship support](https://github.com/mrcalzon02/ImperiumOfMan/wiki/Magnum-Ship-Support) and [classes](https://github.com/mrcalzon02/ImperiumOfMan/wiki/Mercenary-Classes) remain the item-level reference catalogs.

## Acceptance method
Compare matched faction/item tech and role, difficulty, condition, ammo, clone skills, resistances, accuracy, burst size, attack AP, reload AP and repair availability. Use expected effective damage/AP including reloads and actual hits, EHP by damage channel, expected turns to incapacitation, occupied cells and kg, recursive ingredient/time cost, scarcity, resale return, and enemy group pressure. Review candidates exceeding 125% of comparable damage/AP or EHP without compensating costs; 30% lower total costs without compensating restrictions; every positive-return cycle; any AP floor violation or permanent ally bypass. Thresholds are proposed screening triggers, not mandated balance caps. Confirm with same-build clean vanilla/modded runs on identical difficulty and clone builds; record raw metrics and separately identify class/implant/weapon stacking. Public vanilla stats vary by version; source declarations are not runtime exports. Missing values and conditional/native records remain unverified.

Vanilla references: [weapons](https://quasimorph.wiki.gg/wiki/Weapons), [damage and armor mechanics](https://quasimorph.wiki.gg/wiki/Weapons_and_Armor), [crafting](https://quasimorph.wiki.gg/wiki/Crafting), [RealWare progression](https://quasimorph.wiki.gg/wiki/RealWare), [AnCom progression](https://quasimorph.wiki.gg/wiki/AnCom), [Archangel](https://quasimorph.wiki.gg/wiki/Archangel). Mod: [technology](https://github.com/mrcalzon02/ImperiumOfMan/blob/84196e9f47ce332c600273074fbdd5e16b88bbf0/src/Plugin.Technology.cs), [industry](https://github.com/mrcalzon02/ImperiumOfMan/blob/84196e9f47ce332c600273074fbdd5e16b88bbf0/src/Plugin.Industry.cs), [recycling](https://github.com/mrcalzon02/ImperiumOfMan/blob/84196e9f47ce332c600273074fbdd5e16b88bbf0/src/Plugin.IndustryRecycling.cs).
