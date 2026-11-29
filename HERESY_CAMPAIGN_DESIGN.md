# The Writ of Heresy — native integration contract

**Stage:** Authored mission catalog, player-only identity and progression rules committed; native adapter not yet enabled. This is not a released or playable campaign.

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
