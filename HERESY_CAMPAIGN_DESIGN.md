# The Writ of Heresy — native integration contract

**Stage:** Normal campaign integration candidate in development source. The obsolete marker is no longer required. Genuine Inner Writ completion remains mandatory; the process-scoped disposable fixture cannot substitute for it in normal play. Native compilation and headed acceptance of this increment remain required.

After completing The Inner Writ (mission 20), the Magnum is officially declared heretical. Missions 21–30 must present **Magnum vs Imperium**. Magnum is a player identity, not another NPC corporation: no economy, fleet, station claims, technology simulation, diplomacy or autonomous questlines. Use the new Magnum emblem for the player side; the actual Imperial faction retains its existing emblem and world identity.

## Canonical implementation inputs
- `src/HeresyCampaign.cs`: ten authored mission definitions, explicit tiers, office identities, objectives, evidence keys and independently testable progression.
- `src/Art/Magnum/magnum_faction_icon.png`: transparent 64px UI source insignia. Import into the actual mission presentation pipeline before enabling.
- `tools/campaign/heresy-tests`: dependency-free progression harness.

| Mission | Station | Force tier | Issuer | Objective |
|---|---|---|---|---|
| 21 — The Condemnation | iomHesperiaFabrication | 1–2 | Imperial Prefect | Recover |
| 22 — An Appeal in Blood | iomTerra | 3 | Magistrate | Recover |
| 23 — The Witness of Arms | iomPhobos | 4 | Imperial Provost | Recover |
| 24 — The Machinery of Judgment | iomHavoc | 5 | Senior Legate | Sabotage |
| 25 — A Witness Condemned | iomMoom | 6 | Quartermaster-General | Escort |
| 26 — The Machine Does Not Lie | iomFoundryPrimaris | 7 | Magos Logis | Recover |
| 27 — The Measure of Faith | EStation | 8 | Canoness | Recover |
| 28 — The Unquestionable Seal | CalorisPlanitia | 9 | Inquisitorial Interrogator | Recover |
| 29 — The Silence of the Righteous | iomBroadsword | 10 | Imperial Naval Auditor | Recover |
| 30 — The Last Loyal Man | iomTitan | 11 | Lord Justiciar | Hunt |

## Resolve integration hazards before enabling
1. Preserve existing mission IDs, campaign completion and the Chaos questline. The separate heresy controller checks the original completion trigger once, sets Declaration and uses the contiguous evidence triggers for the current mission; never use the +25 standing gate. Existing completed saves get the same one-time activation on the next safe space update, never during a raid.
2. Keep real Imperial faction identity for hostile equipment, formations and deployment. Do not pass the same real faction as both allies and enemies or create a fully simulated Magnum corporation. Native MissionFactory expects a real sponsor object; inspect the installed MGSC assemblies for a native player-only mission path or an isolated, non-simulated sponsor adapter. Explicitly verify no Imperial allied squads, correct hostile allegiance and both labels/icons on the mission card. Until verified, do not register the new story missions.
3. Use explicit tier metadata rather than the normal index/2 calculation. Tier 1–2 PDF and Cadians; 3 Arbites/Valhallans/Steel Legion; 4 Elysians; 5 Krieg; 6 Scions; 7 Skitarii; 8 Sororitas; 9 Ordo Xenos; 10 Grey Knights; 11 Golden Paladins. Include specialist garrison tables on the hostile side at the intended tier, with lower-tier support and bounded points. Never depend on global faction tech level to gate this story. Use native decks and staged encounters.
4. The 10 target sites are existing station records. If ownership changes, preserve the world state and generate the authored Imperial garrison as a story-only detachment. If a station is deleted, use a mission-scoped temporary location based on its original record and body; no permanent station recreation, ownership changes, or replacing an unrelated story mission. Verify actual native support for that overlay; if unavailable, implement a safe local fallback and document it before activation.
5. Use story triggers, not inventory lifetime, for the dossier. Recovery obtains the named record; sabotage secures the mirrored routing record after objective completion; escort secures sworn testimony when the witness arrives alive; final Hunt requires Chaplain death **and** sealed deposition secured before successful extraction. Treat evidence as raid-scoped until extraction, then mark once; prevent duplicate rewards or advancement. Final completion writes Countermand only after all ten evidence flags exist, restores access, leaves current reputation and station ownership intact.
6. Suspend ordinary Imperial contracts during the arc without mutating global faction reputation; preserve normal faction AI, other faction missions, and permanent Imperial strongholds. Gate any Imperial trade restrictions separately from campaign eligibility; no global hostility patch or permanent relation change. Retry on failure; never expire or skip the active mission.
7. Add Chaplain role with existing Golden Paladin equipment and native character art, unique identifier, final-room spawn and deposition pickup. Verify no corruption visuals or supernatural revelation; the Chaplain is genuinely loyal. The final mission debrief only reveals this after extraction. Distinct issuer labels and authored briefing/debrief text must remain visible. Do not automatically claim any station.

## Acceptance
- Build against the installed Quasimorph assemblies; verify the ten native mission records, presentation, correct hostile units, extraction rules, retry, existing saves, old campaign and Chaos compatibility on headed runner.
- Run pure progression harness; check icon at actual small and large sizes; build and inspect actual package before publication.
- Do not release until the runtime adapter and final mission objective are verified.

## Native preview adapter (second increment)

- `src/Plugin.HeresyCampaign.cs` stages the ten native story definitions and an emblem-backed disabled Magnum descriptor, with a detached `Faction` object available only by its explicit ID. Never add an autonomous Magnum faction. The native generator only needs the beneficiary's faction type for naming; equipment and hostile spawn tables are independently specified. Evidence: private runner's reviewed `MGSC.MissionFactory`, `MGSC.MissionSystem`, `MGSC.DungeonBuilder`, `MGSC.Faction`, and `MGSC.SpaceGameMode` metadata from mission API run 45831181826 and native run 46128276617.
- Preview uses the native generated layouts, story-only Imperial detachments, fixed tier equipment and distinct hostile rosters. Ordinary Imperial contracts are blocked at launch, not globally rewritten. Deleted target sites may relocate to an existing station on the original body; an unrelated story mission is never overwritten. If no station on that body is available, the mission waits; further UI feedback/fallback requires native validation.
- The native finish pipeline remains responsible for cargo, cloning and save behavior. Heresy-specific completion bypasses the normal faction reputation/questline/claim path and writes the dossier flags only after success; the Titan raid requires both the Chaplain kill and a transmitted deposition. The Chaplain role reuses the existing Golden Paladin equipment. No custom corruption cues.
- The preview source does not yet implement distinct custom interior profiles, guaranteed final deck count, Imperial trade restrictions, or a dedicated issuer portrait per office. The icon and matchup use native descriptors and the title; actual native mission card rendering and lookup binding need headed verification. A marker-enabled save must not be loaded with the marker absent until tested migration is added. Do not publish a marker-enabled build to Steam.

## Encounter profiles and controlled fixture (third increment)

- The opening mission now has a genuine tier-1 PDF deck followed by tier-2 Cadians. The other nine missions retain explicit tiers. Separate tier-1 hostile tables and stage-aware equipment overrides avoid live-tech contamination.
- All ten missions have distinct route geometry profiles, using existing Imperial atlas assets without changing the registered texture indices. Earlier raids avoid automatic roster doubling; tier 7 onward use the existing campaign population multiplier. These are native layout profiles, not ten newly authored tilesets or entirely hand-built maps. Final stage count remains native.
- Peaceful Imperial-owned station access is blocked during the declaration, with a launch-level guard. Story mission access and recorded reputation are preserved. Remote or indirect trade routes still require separate verification.
- An empty `enable-heresy-preview.txt` still requires actual Inner Writ completion. An explicit `fixture-slot-2` marker allows a disposable save in slot 2 to start the arc using a distinct fixture prerequisite trigger, never by forging the completion of the original campaign. Do not enable that mode in a real campaign. Runner integration and headed proof remain outstanding.

## Build repair and fixture handoff

Native run [46294990247](https://github.com/mrcalzon02/Dens-Mortis/actions/runs/46294990247) failed with CS1003 at the old/new route-list boundary. The missing separator is corrected. Fixture activation is now process-scoped through `IOM_HERESY_FIXTURE=fixture-slot-2`, supplied only by the protected headed session; a disk marker can enable only the ordinary preview with its genuine campaign prerequisite. Slot 2 remains mandatory for fixture activation. No persistent preview marker is installed by the runner. The previous compiled candidate 9392ab1 did not contain these changes; compile and headed acceptance must be performed on this corrected source.

## Endgame encounter refactor — current design supersedes earlier tier-based population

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


## Normal integration and authored combat deck counts

The default registration path now stages the ten story records without a disk marker. Declaration is recorded only once the first quest exists or is successfully generated; the real prerequisite is unchanged. Normal play ignores the fixture prerequisite even if it survives in a disposable save. The separate process environment and slot-2 guard remain for the headed runner. The native generator's initial combat stage-count calculation is scoped to recognized Heresy quests and leaves other missions untouched. The anchored transpiler fails closed (no campaign registration) if the installed native method no longer has exactly one matching stage-count calculation. Counts 21–30 are 3,3,4,4,5,5,6,6,7,7, not counting any native arrival shuttle. New offers verify all expected stage IDs before they can enter the mission list. Existing generated floors are preserved; no direct save changes. The normal quest tracker shows authored count and does not expose the fixture prerequisite. The original 20 Imperial quests and independent Chaos campaign retain their native generation paths. Previous historical preview instructions above are superseded. Source changes only; native compile, headed boot and all ten extraction/retry cases must be confirmed before Steam publication.

Heresy missions also use the native campaign caption hook and an explicit raid-scoped Imperial terrain palette for the authored garrison even at neutral or subsequently captured sites. This enables the Imperial room furnishing, native doors, minimap terrain and intermediate-floor facility paths without adding Heresy to the original standing-gated campaign predicate, changing station ownership or altering ordinary Chaos terrain.


## Native plan and extraction validation

The protected fixture now builds detached native mission plans for all ten definitions on its actual installed game records and emits IOM_HERESY_PLAN_PASS/FAIL and a summary. The audit is process- and slot-2-only, does not insert its diagnostic missions or pass progress flags, and restores Unity random state. New offers validate final stage, evidence/objective payload, enemy roster, disabled native allies and lift presets; invalid generation is deferred with a five-second retry bound. Existing unrelated story missions and stations are not replaced. Native MissionFinished can include VictoryDeath, so living extraction is checked before native victory handling and again before recording evidence. Full deck geometry, AI placement, live completion and save/retry behavior still require headed gameplay, regardless of plan results.
