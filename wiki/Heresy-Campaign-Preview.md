# The Writ of Heresy — Imperial quests 21–30

**Integrated in the 1.1.15 Steam release:** normal source registration no longer requires a preview marker. The arc begins only after actual Inner Writ completion and successful generation of quest 21. The combined build passed native compilation and local installation and is published on Steam. Its full gameplay sequence remains unconfirmed. Ten quests pit the Magnum against the Imperium; enemy equipment tier does not downgrade the player's tech or mission difficulty.

| Mission | Station | Force tier | Combat decks | Issuer | Objective |
|---|---|---|---:|---|---|
| 21 — The Condemnation | iomHesperiaFabrication | 1–2 | 3 | Imperial Prefect | Recover |
| 22 — An Appeal in Blood | iomTerra | 3 | 3 | Magistrate | Recover |
| 23 — The Witness of Arms | iomPhobos | 4 | 4 | Imperial Provost | Recover |
| 24 — The Machinery of Judgment | iomHavoc | 5 | 4 | Senior Legate | Sabotage |
| 25 — A Witness Condemned | iomMoom | 6 | 5 | Quartermaster-General | Escort |
| 26 — The Machine Does Not Lie | iomFoundryPrimaris | 7 | 5 | Magos Logis | Recover |
| 27 — The Measure of Faith | EStation | 8 | 6 | Canoness | Recover |
| 28 — The Unquestionable Seal | CalorisPlanitia | 9 | 6 | Inquisitorial Interrogator | Recover |
| 29 — The Silence of the Righteous | iomBroadsword | 10 | 7 | Imperial Naval Auditor | Recover |
| 30 — The Last Loyal Man | iomTitan | 11 | 7 | Lord Justiciar | Hunt |

## Endgame profiles

The player has already completed the first twenty Imperial quests. All ten Heresy quests use native mission difficulty 5 and story display difficulty 11; enemy equipment tier remains exclusively an authored roster/equipment selector. The original tier 1–2 Guard progression and tiers 3–11 specialist choices remain unchanged. No player equipment downgrade, faction technology rollback, or tier-based quest unlock is introduced.

| Quest | Base hostile points per deck | Regular roster target | Supplemental roster ceiling | Base item points |
|---|---:|---:|---:|---:|
| 21 | 2400 | 88 | 120 | 900 |
| 22 | 2600 | 76 | 112 | 960 |
| 23 | 2700 | 72 | 104 | 980 |
| 24 | 2800 | 68 | 100 | 1000 |
| 25 | 2900 | 64 | 96 | 1020 |
| 26 | 3000 | 60 | 92 | 1040 |
| 27 | 3100 | 56 | 88 | 1060 |
| 28 | 3200 | 52 | 84 | 1080 |
| 29 | 3300 | 48 | 80 | 1100 |
| 30 | 3500 | 44 | 76 | 1200 |

These are provisional normal-preset generation targets, not measured physical spawn counts. Hostile and item budgets respect native preset multipliers. The scoped regular-enemy roll adds bounded whole-squad reserves only when below target; it never clones guaranteed specialist formations, the Chaplain, VIP or event groups. Already-native squads are retained even if their count exceeds the supplemental ceiling; no additional squads are added in that case. Existing non-Heresy campaign doubling remains intact. The opening Hesperia profile grows to 84×78 to support more infantry. Existing offered plans migrate when a previously ungenerated floor is populated; no direct save edits or rewriting already-generated floors. Actual placement, FPS and encounter balance still require headed evidence. No additional reinforcement-wave mechanic is implemented in this increment.

Authored deck counts are fixed at 3, 3, 4, 4, 5, 5, 6, 6, 7, 7. Native arrivals are additional noncombat locations where applicable; native lifts, sabotage rooms, escort bunkers and objective placement remain in use. The optional quest tracker displays the combat-deck count. Imperial field facilities use existing native-compatible placements on eligible intermediate decks. Previously generated preview raids are not rewritten. Exact headed generation and successful extraction of all ten quests are still outstanding.



## Playing the continuation

Finish the normal Inner Writ chain and extract alive. The next offer uses the real native progression rather than a preview marker or a fabricated tech reset. A failed extraction, including a victory that ends in the mercenary's death, does not advance the story. Use the quest tracker to inspect the new offer and combat deck count. The investigation follows the accusation through ten stations, ending at Titan; final briefing/debriefing revelations are intentionally not spoiled here. Field workbenches, kitchens and supported processing machines are requested on eligible service decks; they are not guaranteed safe rooms or free supplies. See [Rooms and Configuration](https://github.com/mrcalzon02/ImperiumOfMan/wiki/Rooms-and-Configuration).

---
[Home](https://github.com/mrcalzon02/ImperiumOfMan/wiki/Home) · Source: [development baseline](https://github.com/mrcalzon02/ImperiumOfMan/commit/8d05cf42e7d2fdf7d4fc53ad50298d176446a843) · [src/HeresyCampaign.cs](https://github.com/mrcalzon02/ImperiumOfMan/blob/8d05cf42e7d2fdf7d4fc53ad50298d176446a843/src/HeresyCampaign.cs) · [src/Plugin.HeresyCampaign.cs](https://github.com/mrcalzon02/ImperiumOfMan/blob/8d05cf42e7d2fdf7d4fc53ad50298d176446a843/src/Plugin.HeresyCampaign.cs)

The Heresy-specific deck captions and Imperial raid interior selection are integrated independently of the original campaign's standing checks. The authored detachment uses Imperial room/facility treatment even on neutral or captured sites; station ownership and ordinary mission palettes are unchanged. Previously generated raids retain their saved palette.

### Validation increment

A protected fixture can now build and report all ten native plans without accepting or completing any quest. Fresh offers check the final objective, authored hostile roster, no native ally allocation and lift presets. VictoryDeath does not count as extraction for this arc. This validates planned integration when run, not actual room placement, combat, or every extraction path.
