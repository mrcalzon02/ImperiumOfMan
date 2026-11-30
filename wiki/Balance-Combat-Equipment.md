# Combat equipment balance

[Overall evaluation](https://github.com/mrcalzon02/ImperiumOfMan/wiki/Balance-Evaluation). Source baseline: 84196e9f47ce332c600273074fbdd5e16b88bbf0. 37 player weapons and all 23 armor-set families (53 Imperial pieces across 13 sets plus alternate torso; 40 Chaos pieces across 10 sets). Set totals include all four slots. Individual piece definitions and appearance are in [Imperial Armor](https://github.com/mrcalzon02/ImperiumOfMan/wiki/Imperial-Armor) and [Chaos Equipment](https://github.com/mrcalzon02/ImperiumOfMan/wiki/Chaos-Equipment). Unknown donor fields must not be treated as zero.

## Vanilla benchmarks
AZ-96 TL1: 23–36, range 5, magazine 30, reload 5 AP, 1.52 kg, condition 100. Mantis M3 item TL4 (faction progression may list TL3): 23–31, 3/5 burst, range 4, mag 20, reload 3, 2.06 kg, condition 120. Retribution item TL8 (faction access near TL7): 30–55, 3/6 burst, range 5, mag 48, reload 6, 5.81 kg, condition 280. Beast: 36–72, range 6, mag 120, reload 7, 6.29 kg. See [vanilla weapons](https://quasimorph.wiki.gg/wiki/Weapons). These are reference anchors, not exhaustive one-to-one donor matches.

## Imperial weapons
Raw damage range, range/magazine/reload AP, kg and maximum durability. ? = donor/runtime value not verified. Melee range is not directly comparable to ranged reach. Actual burst, hit chance, skill, crit, penetration, ammo, status and action cost must be tested.
|TL|Weapon|Raw damage|Range/mag/reload|kg|Condition|Evaluation|
|---:|---|---|---|---:|---:|---|
|1|Lasgun|12–25|7/10/2|3|100|AZ-96: lower raw, longer range, faster reload|
|3|Long-Las|32–58|9/10/3|3.2|110|Long-range precision; test hit chance versus short-range Mantis|
|3|Plasma Pistol|19–33|3/7/4|2.1|110|Short-range energy; modest raw damage, charge cost|
|3|Judgement|28–60|?/5/?|?|?|Shotgun donor; pellet/point-blank pressure, low magazine|
|3|Arbites Shock Maul|23–31|melee|?|?|Shock/stun may dominate raw melee damage|
|3|Winter-pattern Lasgun|16–29|7/12/2|3|120|Improved Lasgun; modest, cold loadout synergy|
|3|Steel Legion Lascarbine|19–28|5/16/3|1.7|?|Light four-pulse fire; compare total burst/AP with Mantis|
|4|Bolter|19–35|6/20/4|4|110|Heavy, raw comparable to early rifle; compatible ammo effects; craft TL5|
|4|Bolt Pistol|26–38|5/7/2|1.15|?|Good compact sidearm; compare reload and ammo availability|
|4|Elysian Drop Lascarbine|18–26|5/11/2|0.95|?|Mobility outlier, smaller magazine and lower raw damage|
|5|Melta Rifle|30–50|2/60/4|2.8|110|Short reach; verify gas per cast, not magazine alone|
|5|Bolt Rifle|35–52|8/16/3|3.6|?|Long range and quick reload; inspect actual burst|
|5|Krieg Siege Lasgun|22–34|?/9/3|3.55|135|Small magazine, modest damage; durability trade|
|5|Krieg Engineer Shotgun|38–66|?/3/?|?|?|High close burst, tiny magazine; actual pellet hits|
|5|Krieg Entrenching Tool|30–39|melee|?|?|Low logistics melee; evaluate AP and wound effects|
|6|Hot-shot Lasgun|27–40|6/9/4|3.8|?|Three-charge fire, frequent reload; Targeter synergy|
|7|Galvanic Rifle|44–62|8/8/4|4.1|120|Strong precision per shot; capacity/reload constrain sustained output|
|7|Vanguard Arc Rifle|12–36|?/12/?|?|?|Shock override/status, not raw DPS role|
|8|Sororitas Bolter|35–54|6/15/4|4.4|145|Compare Retribution 30–55 but much larger mag|
|8|Sororitas Flamer|36–65|4/50/?|4.8|120|Area/fire and fuel cost; short range|
|9|Inquisitorial Power Blade|49–65|melee|1.35|110|Very light; compare attack AP and charge cost|
|9|Inquisitorial Needle Pistol|23–36|5/8/?|1.1|95|Poison/status not direct burst; test resistance and stacking|
|10|Nemesis Force Sword|56–74|melee/12/?|2.45|170|Powered melee endgame; AP, charge, Chaos matchup|
|10|Psycannon|43–64|7/21/?|7.1|230|Single/3 burst; compare Beast 120 mag and much lighter|
|10|Power Fist|49–66|melee/10/?|1.9|155|Powered melee; charge and AP constraints|
|11|Golden Nemesis|61–80|melee/14/?|2.5|200|~8.5% midpoint gain over Nemesis; stronger condition and capacity|
|11|Golden Psycannon|47–69|7/24/?|7.3|260|~8.4% midpoint gain over Psycannon; capacity/condition increase|

## Chaos weapons
|TL|Weapon|Raw damage|Range/mag/reload|kg|Condition|Evaluation|
|---:|---|---|---|---:|---:|---|
|1|Fury Fang knife|20–27|melee|0.45|50|Light starter melee; compare attack AP|
|2|Shard Pistol|23–34|4/10/?|0.55|80|Compact status ammunition; accessibility concern|
|3|Spawnbone Maul|46–57|melee|1.9|120|High early midpoint, slow attack offsets; test actual AP|
|4|Bound Cleaver|44–60|melee|1.4|145|High damage and light; compare wound and AP|
|5|Warp-Claw Gauntlet|24–32|1/9/?|1.10|150|Low raw, charge and claw effects|
|6|Excruciator Carbine|18–43|5/18/?|2.95|180|Two-shot burst/status; compare Mantis or native energy|
|7|Fleshmetal Projector|54–72|4/4/?|4.5|200|High piercing damage, 4 shots only, short reach|
|8|Reforged Harvester|33–52|6/40/?|7.4|270|5/8 burst vs vanilla heavy guns; ammunition burden|
|9|Hellforged Blade|47–66|1/12/?|2.4|185|Two charge consumption; compare powered melee|
|10|Shadowblade|65–90|1/10/?|1.85|220|Finale reward; high damage and low mass, test charge/AP|

## Armor
Resistance order: blunt / pierce / laceration / fire / cold / poison / shock / beam (plus Chaos in Chaos table). Listed zeros for explicitly absent channels; ? means not evaluated, not zero. Resistance is not percentage reduction: vanilla reference formula is reduction = 1−exp(−R/51). Relative same-channel EHP multiplier is exp(delta R/51); +10 R ≈ +22%, +20 ≈ +48%. Condition, caps, wounds and mixed damage complicate practical survival.

### Vanilla full-set anchors
|Item TL|Set|kg|Resistance totals|Condition|
|---:|---|---:|---|---|
|1|Battue|2.8|11/14/0/13/6/0/5/0|50–80|
|2|Arbiter|8.9|45/36/19/0/30/0/0/0|110|
|3|Bloodbath|13.4|19/64/49/40/0/0/34/0|170|
|4|Cadet|10|31/55/0/31/0/0/40/0|125|
|5|Legend|13|47/72/41/0/0/53/0/0|180|
|7|Carnage|15.3|49/64/60/55/0/0/44/39|200|
|10|Warlord|16.5|66/77/73/66/0/0/55/55|240|

### Imperial full-set screening
|TL|Set|kg|Resistance totals|Condition|Evaluation|
|---:|---|---:|---|---|---|
|1|PDF|5.05|18/23/18/0/4/0/0/0|75–105|Above Battue ballistic but heavier|
|2|Cadian|8|32/36/32/0/4/0/0/0|75–110|Arbiter comparable pierce, Cadian lower blunt, higher cut|
|3|Arbites|donor|police donor; cut ×1.33|donor|Specialist cut, alternate heavier torso|
|3|Valhallan|4.28|pierce 16, cold 52, cryo 21; donor otherwise|?|Strong cold/light, weaker ballistic|
|3|Steel Legion|7.75|pierce 36, cold 13, poison 52; donor otherwise|?|Very strong early poison counter|
|4|Elysian|5.7|blunt 21, pierce 27; donor otherwise|?|Light but below Cadet ballistic|
|5|Krieg|?|48/56/27/15/17/26/?/?|?|Below Legend pierce, cut, poison; generalist|
|6|Scion|?|49/67/41/28/?/11/16/37|?|Mid-late hybrid; Targeter synergy|
|7|Skitarii|8.75|31/39/21/23/?/31/62/20|?|Shock resistance specialist, low ballistic|
|8|Sororitas|15|69/79/46/61/29/?/?/41|donor|Exceeds Carnage blunt/pierce, lower cut; heavy|
|9|Ordo Xenos|7.7|50/61/33/28/?/25/?/24|155|Excellent mobility/generalist, below endgame tank|
|10|Paladin|20|88/100/55/55/55/?/23/52|280|Pierce +23 vs Warlord, cut/shock lower, heavy; Chaos entry missing in explicit sheet|
|11|Golden Paladin|20.5|97/109/64/64/64/?/28/61|320|Pierce +9 vs Paladin, stronger broad profile, small weight cost|
Paladin vs Warlord: +23 pierce ≈ 57% more same-channel EHP, +22 blunt, but −18 cut and −32 shock. Golden vs Paladin +9 pierce ≈ 19% more same-channel EHP. Neither is universal superiority. Paladin Chaos resistance wording warrants runtime verification against explicit replaced sheet.

### Chaos full-set calculated values
Slot coefficients: torso 1; other slots .57/.75/.49 for resistance, .5/.74/.47 for mass. Round each slot separately as in source. All four pieces per family included. Full-set resistance order adds Chaos last.
|TL|Set|kg|Resistance totals|Condition|Evaluation|
|---:|---|---:|---|---:|---|
|1|Hidewraps|2.58|14/6/19/0/11/0/0/0/0|55|Early lightweight|
|2|Ritual Flak|5.96|25/11/48/0/19/0/0/0/0|90|Cut-biased, ballistic weak|
|3|Ribplate|11.11|68/29/36/25/0/0/0/0/0|130|Strong blunt, piercing counter|
|4|Possessed Carapace|10.17|42/51/45/29/23/0/0/0/23|154|Broad and Chaos protection|
|5|Talon Plate|8.13|34/56/51/34/25/0/0/0/29|155|Light piercing specialist|
|6|Forge Carapace|11.93|48/51/42/45/0/0/90/0/25|185|Extreme shock; compare Skitarii|
|7|Fleshmetal Plate|15.85|62/104/51/34/0/0/25/0/39|215|Very high pierce; alternate channels|
|8|Soulforge Siege Plate|19.78|102/87/53/96/0/0/29/0/48|255|Heavy blunt/fire tank|
|9|Hellforged Panoply|18.70|70/82/62/56/0/0/16/0/107|270|High anti-Chaos, heavy|
|10|Shadowbound Plate|15.17|70/70/64/59/42/0/30/0/143|285|Extreme Chaos protection; verify caps|
Shadowbound and Hellforged require dedicated Chaos-channel tests and caps review. Distinct counterplay is preferable to flattening all resistances.

Vanilla sources: [AZ-96](https://quasimorph.wiki.gg/wiki/AZ-96), [Mantis M3](https://quasimorph.wiki.gg/wiki/Mantis_M3), [Retribution](https://quasimorph.wiki.gg/wiki/Retribution), [Battue](https://quasimorph.wiki.gg/wiki/Battue), [Arbiter](https://quasimorph.wiki.gg/wiki/Arbiter_Set), [Bloodbath](https://quasimorph.wiki.gg/wiki/Bloodbath_Pattern), [Cadet](https://quasimorph.wiki.gg/wiki/Cadet_Set), [Legend](https://quasimorph.wiki.gg/wiki/Legend_Set), [Carnage](https://quasimorph.wiki.gg/wiki/Carnage_Pattern_Set), [Warlord](https://quasimorph.wiki.gg/wiki/Warlord_Pattern_Set), [armor mechanics](https://quasimorph.wiki.gg/wiki/Weapons_and_Armor). Mod catalogs: [weapons](https://github.com/mrcalzon02/ImperiumOfMan/wiki/Imperial-Weapons), [armor](https://github.com/mrcalzon02/ImperiumOfMan/wiki/Imperial-Armor), [Chaos equipment](https://github.com/mrcalzon02/ImperiumOfMan/wiki/Chaos-Equipment). This is static screening; no live damage/AP or spawn tests performed.
