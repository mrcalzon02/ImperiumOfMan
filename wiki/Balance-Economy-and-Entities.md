# Utilities, item chips, manufacturing and entity balance
[Overall evaluation](https://github.com/mrcalzon02/ImperiumOfMan/wiki/Balance-Evaluation). Source baseline 84196e9f47ce332c600273074fbdd5e16b88bbf0; static audit.

## Utility and ammunition
|System|Tech/access|Evaluation against vanilla role|
|---|---|---|
|Servitor backpack|3|9 cells, 0.01 kg, condition 120, price 600, 65% discount, servo and -2 reload AP. Archangel TL7: 18 cells, 1.3 kg, 220 condition, price 900, 65%, servo and -1 AP. Smaller capacity not necessarily compensation for better reload; high priority.|
|Elysian harness|4|8 cells, 0.22 kg, price 120, 70% discount. Buffalo 24 cells, 0.8 kg, 25% discount, price 375. Small harness excels with dense heavy stacks; compare occupied cells, not capacity alone.|
|Corpse Starch and Dirty Corpse Starch|Imperial floor/recipe|4–16 clean rations per newly generated floor at default (2060–8240 calories), dirty ceil(clean/4). Greater supply than normal scavenging may trivialize attrition. Dirty is an output; not an input.|
|Tanna|Valhallan|−25 cold buildup; environment-specific counter rather than general defense.|
|Spare Filter|Steel Legion|+24 durability; compare equivalent repair use and replacement cost.|
|Skitarii repair kit|7|+38 durability; evaluate repair per kg and ingredient value.|
|Tempestus Targeter|6|+0.10 ranged accuracy, −0.10 scatter, −8 shock; measure stacked accuracy and cost of shock weakness.|
|Auspex|Skitarii|One-floor survey; compare time saved and native scouting.|
|Devotional Ward|Sororitas|Burn counter; compare native burn treatment and action costs.|
|Aegis Ward|10|−150 Q, 8 turns; compare native suppression consumables and duration.|
|Golden Aegis Ward|11|−220 Q, 10 turns, Purity Seal cost; check combined ward/implant cooldown and stacking.|
|Las Clips and specialty power packs|1 onward|Standardized logistics but 12-unit Las Clip batch/3h; compare rounds consumed per successful kill and renewable inputs.|
|Bolt Clip|4|1.02 pierce multiplier; shared Heavy-family compatibility is the main interaction risk.|
|Kraken|5|0.95 pierce; verify armor/penetration behavior rather than judging multiplier alone.|
|Metal Storm|6|0.52 laceration; burst and wound effects can outweigh reduced raw damage.|
|Helfrost|6|0.86 cold; counter cold-vulnerable enemies.|
|Antiphasic|7|0.87 shock; compare stun/disable effects.|
|Inferno|8|0.88 fire; test burn and area effects.|
|Hellfire|9|0.89 poison; measure status resistance and stacking.|
|Tempest|10|0.93 beam; compare target resistance.|
|Melta/plasma/arc/occult ammunition|Weapon and faction gated|Evaluate actual per-cast units, status and faction recipe access; native ammo fallback and cross-compatible weapons matter.|
|Medicine, food, materials, tools, implants and repair items|Catalog-specific|Compare HP/status removed per action, per kg, recipe hour and recursive cost. Do not treat crafting intermediates as combat equipment; compare throughput and sale value.|
|Cybernetics|38 implants + 10 parts|Three-charge active items and replacement parts; review all socket combinations, Bulwark Chest, Survey Cranium, Gantry Arm, Mars Recoil Hand. Test AP floors, stat caps, resistance and cooldown interactions.|
|Mercenary classes|Necromancer T3/+25 standing/contract; Engineer T5 Havoc; Vigils T10 Titan|Four ranks; compare summon, repair/recovery and banishment versus native perk effects; track resources and per-raid value.|

Full catalog cross-reference (including [individual implant/part modifiers](https://github.com/mrcalzon02/ImperiumOfMan/wiki/Cybernetics#individual-balance-audit-current-source-declarations)): [Utilities and Ammunition](https://github.com/mrcalzon02/ImperiumOfMan/wiki/Utilities-and-Ammunition), [Cybernetics](https://github.com/mrcalzon02/ImperiumOfMan/wiki/Cybernetics), [Mercenary Classes](https://github.com/mrcalzon02/ImperiumOfMan/wiki/Mercenary-Classes), [Deployables](https://github.com/mrcalzon02/ImperiumOfMan/wiki/Deployables). Native [Archangel](https://quasimorph.wiki.gg/wiki/Archangel), [Buffalo](https://quasimorph.wiki.gg/wiki/Buffalo).

## Item chips and research
A physical chip teaches one selected recipe; duplicates can be wasted, while native armor-set and default-ammunition unlocking may grant related patterns. Data Rack yields 5–8 chips, average 6.5; it has item TL3 and a shared recipe, exact single output per 48 hours for 1 communication relay (Switchboard), 1 quasi sensor, 1 research disk (Data), and 1 AI module, with no ordinary doubling/halving. Rack mass 1.4 kg and price 650; 12% loot parameter. Twelve native basic faction archives are filtered to usable low-tier production patterns, not unrestricted TL10 faction disks. first basic, second faction when pools exist, subsequent rolls 40% faction. Expected ~2.8 faction and ~3.7 basic chips with populated pools, not guaranteed unique knowledge. Measure expected unique recipes per rack by actual pool weights and existing knowledge; audit station ownership, standing, tech, chip acquisition, recipe unlock, duplicates and cost. Do not equate the number of recipes in a pool with guaranteed access.
Occult research has six ranks (Culture, Distillation, Manifestation, Binding, Infusion, Soulforge). Capabilities do not automatically grant patterns; faction acquisition and learned patterns must remain required. Audit extra outputs, −15/−30% time, multiple production lines and queued orders as combined throughput. [Data Rack roller](https://github.com/mrcalzon02/ImperiumOfMan/blob/84196e9f47ce332c600273074fbdd5e16b88bbf0/src/DataRackRoller.cs), [registration](https://github.com/mrcalzon02/ImperiumOfMan/blob/84196e9f47ce332c600273074fbdd5e16b88bbf0/src/Plugin.DataRack.cs), [occult production catalog](https://github.com/mrcalzon02/ImperiumOfMan/wiki/Occult-Research-and-Production).

## Recipes and economy
Ordinary IndustryRecipe halves each ingredient rounded up (minimum one), doubles output, preserves hours; this can reduce per-unit input cost 50–75% and halve production hours per unit compared with prior definitions, not necessarily versus vanilla. Native fallback, station manufacture and occult helpers differ. Evaluate recursive inputs, time, scarcity, knowledge, disposal, resale and recovery rather than recipe length alone.

|Current source example|Input|Output / hours|Finding|
|---|---|---|---|
|Ore and water|None|4 / 3h each|Intentional renewable baseline; check sale/time value|
|Refined metal|2 ore|4 / 6h|2× conversion; recursive ore cost zero excluding time|
|Conductive scrap|2 ore|4 / 2h|Renewable cable feedstock|
|Cable|2 conductors|2 / 3h|No self-feed; track upstream time|
|Silicate|2 ore|4 / 2h|Glass-chain foundation|
|Glass|1 silicate|4 / 2h|High throughput, recycling cycle|
|Industrial glass|2 silicate|4 / 4h|Alternate high-quality branch|
|Biomass|1 flesh + 1 water|8 / 12h|Organic source; check clone-vat cost|
|Clean starch|1 ration base + 1 wrapper|8 / 3h|High food supply plus floor rations|
|Dirty starch|1 biomass + 1 wrapper|6 / 2h|Output only; no starch-input loops|
|Lasgun|1 plate + 1 fitting + 1 weapon component|2 / 12h|6 direct hours/item before upstream inputs|
|Las Clips|1 cell + 1 housing|12 / 3h|0.25 direct hours/unit; compare use rate|
|Paladin full set|Four component orders|2 sets / 111h|55.5 direct hours/set vs vanilla Warlord 200h (72.25% lower, excludes upstream)|
|Golden full set|Four component orders|2 sets / 137h|68.5 direct hours/set (65.75% lower than Warlord; excludes upstream)|

**Confirmed quantity cycle:** 2 Glass → 4 cullet → 4 silicate → 16 Glass. Industrial glass 2 → 2 cullet → 2 silicate → 4 industrial glass. These amplify quantity, not necessarily net profit; verify time, sale values and recovery. Clone vat: 9 biomass → 1 human flesh → 8 biomass + water consumed in return conversion; base direct cycle is lossy by 1 biomass; test output upgrades. Other parts cost skin 3, arm 5, leg 6, skull 5, rib 3, dog/spider meat 3, claw/joint 4 biomass. Test all organic recycle paths before claiming exploit-free.
Sources: [industry](https://github.com/mrcalzon02/ImperiumOfMan/blob/84196e9f47ce332c600273074fbdd5e16b88bbf0/src/Plugin.Industry.cs), [recycling](https://github.com/mrcalzon02/ImperiumOfMan/blob/84196e9f47ce332c600273074fbdd5e16b88bbf0/src/Plugin.IndustryRecycling.cs), [clone vat](https://github.com/mrcalzon02/ImperiumOfMan/blob/84196e9f47ce332c600273074fbdd5e16b88bbf0/src/Plugin.OccultCloneVat.cs), [vanilla crafting](https://quasimorph.wiki.gg/wiki/Crafting), [crafting economy](https://github.com/mrcalzon02/ImperiumOfMan/wiki/Crafting-and-Economy), [manufacturers](https://github.com/mrcalzon02/ImperiumOfMan/wiki/Manufacturers-and-Freight). Existing historical recipe reference: 368 Magnum, 303 station, 80 conditional rows. These 751 rows are an older static source snapshot, not proof every current live recipe is present; dynamic/native and conditional resolutions require runtime extraction.

## Chaos combat entities
Raw source base HP/AP; difficulty, donor attributes, armor and status alter real encounter values. Native references are difficulty-sensitive: public RealWare Hard figures are examples (early 35–60 HP and 1–2 AP; TL3 Warhead 100/3; TL6 Brigadier 145/3; TL7 Scout of Hades 200/4; late elites 175–300/4), not normalized numerical ratios.
|TL|Entity|HP/AP|Evaluation|
|---:|---|---|---|
|1|Fury|54/3|18 laceration strike; high early tempo vs workers|
|2|Accursed Mutant|53/2|13 pierce and shard attack; manageable alone|
|2|Torment|112/3|26 laceration; disproportionate early pressure|
|3|Spawn|148/2|48 blunt, 9 pierce resistance; high HP but identifiable counter|
|4|Possessed|178/3|32 pierce/29 cut resistance, strike 34; significant early elite|
|5|Warp Talon|134/4|Mobility and 27 pierce strike; high AP threat|
|6|Venomcrawler|172/2|Shock weak (3); shock burst threat|
|7|Obliterator|224/2|48 pierce, 10 shock; slow armored heavy|
|8|Soul Grinder|246/2|47 blunt, 48 fire, 8 shock; counter with shock|
|9|Daemon Prince|250/3|46 Chaos strike; ward synergy changes outcome|
|10|Be'lakor|360/3|32 Chaos strike, two crystals each +12 resistance; evaluate anchors and boss phases|
Body Chaos resistance scales TL×5. Eleven natural attacks and five integral guns are enemy-only, not portable player items; verify corpse stripping and any drops. See [Chaos Enemies and Pacts](https://github.com/mrcalzon02/ImperiumOfMan/wiki/Chaos-Enemies-and-Pacts).

## Imperial and allied entities
|TL|Formation/roles|Evaluation|
|---:|---|---|
|1–2|PDF, standard Guard, Cadian|Baseline troops; measure group AP, ammo and injury rates against early vanilla units|
|3|Arbites Vigilant/Subductor, Valhallan rifleman/marksman, Steel Legion trooper/support|Role-specific armor and cold/poison/cut counters|
|4|Elysian rifleman/spotter|Light mobile force; compare actual AP and sight|
|5|Krieg siege rifleman/engineer|Ranged and support pressure; test narrow corridors|
|6|Scion/Targeter specialist|Accuracy stacking; compare Brigadier role|
|7|Skitarii Ranger/Vanguard|Shock and range counterplay|
|8|Battle Sister/Flamer|Fire and heavier armor; assess mixed damage|
|9|Interrogator/Pistoleer|Status and specialist melee|
|10|Paladin/Gunner/Armsman|High protection and weapon pressure; compare late elite native packs|
|11|Golden Paladin/Armsman|Compare vanilla TL10; compound durability and burst|
Native donor role records, loadouts and spawn logic require live HP/AP exports; no invented values. Heresy campaign after Imperial progression: enemy formation tier is not a player-equipment reset; assess numbers, floors, recovery, safe corridors and total damage/AP instead.

Security intrusion permanently deploys the selected highest upgrade at up to three locations on eligible non-story raids, rather than one expendable vanilla unit per consumed item. Upgrade paths should not stack variants. Check no duplicate on reentry, allied survival and replacement cost. Ship support: up to three mercenary pod troops plus extra calls, gunfire and supply branches. Measure ally contribution, action economy, ammunition/food/medicine saved, friendly fire and mission exclusion. Native deployables and additional production routes: compare effective ally HP/AP, damage, recoverability, cost and loot. Summoned entities/class perks require the same test. Stations, asteroid sites, workbenches, kitchens and machinery are economic/mission entities; evaluate access, throughput and reward density, not combat DPS.

## Remaining validation
[Vanilla RealWare](https://quasimorph.wiki.gg/wiki/RealWare), [Imperial Progression](https://github.com/mrcalzon02/ImperiumOfMan/wiki/Imperial-Progression), [Security Intrusion](https://github.com/mrcalzon02/ImperiumOfMan/wiki/Security-Intrusion), [Ship Support](https://github.com/mrcalzon02/ImperiumOfMan/wiki/Magnum-Ship-Support), [Quest Campaigns](https://github.com/mrcalzon02/ImperiumOfMan/wiki/Quest-Campaigns), [Stations and Factions](https://github.com/mrcalzon02/ImperiumOfMan/wiki/Stations-and-Factions). Runtime export needed for exact donor/conditional data, per-item native matching and current full recipe registry. Record effective AP, damage, status, armor, prices, ingredient totals, loot and chip acquisition over matched seeded trials. No gameplay changes or runtime results claimed.
