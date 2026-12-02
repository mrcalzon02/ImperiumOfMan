# Fail-safe native AI and targeting compatibility

This is a compatibility candidate, not a completed Quasimorph 1.1 integration.
Keep stable content IDs and saved campaign state. Native source compatibility,
Unity bundle loading and gameplay remain release gates.

- Core Harmony hooks remain fail-fast. Ship targeting (including drawer input),
  class targeting, the optional corpse hint and legacy Krieg defense use separate
  Harmony owners. A failed optional group is rolled back without touching core
  or other mods. Its guarded entry points remain unavailable.
- Ship call-ins cannot open unsupported targeting; targeted class actions are
  disabled before spending AP or items. Non-targeted attunement remains available.
- Troop call-ins require the audited legacy follow and elevator transfer members.
  Missing APIs disable troop delivery only, not supply or fire support.
  If a spawn succeeds but behavior configuration fails, keep that ally, do not
  retry the delivery, and disable future troop call-ins. This is not a migration
  to the new native direct-order system; that needs the beta assembly.
- Krieg units retain donor AI when the old DefenseOnly flag is unavailable.
  Do not invent an Assaulting/Fighting/Defending mapping.
- The 11 Chaos enemy preset IDs are retained; each registered custom combat role
  inherits an independent native donor preset. Legacy scalar settings are applied
  only when the native member and value type match.

Validation: compile against the installed stable and beta builds independently;
verify startup, actual target controls and cancellation, ordinary native player
targeting, supply, troop call-in and transfer, custom class AP/item accounting,
Krieg NPC behavior, and save/load. Exercise unknown native signatures to verify
that optional groups disable and do not intercept vanilla input. Critical
registration, missing native types, changed method bodies and Unity asset
bundle compatibility cannot be guaranteed by reflective guards alone.

## Signature preflight

Before installing an optional group, every reviewed Prefix/Postfix must resolve
one declared native method with the expected return type, instance/result
bindings, named arguments and injected instance fields. No hooks are installed
for a group whose preflight fails. Verify owner membership after each patch.
The portable regression executable under tools/compatibility/native-hook-tests
covers 15 legacy and deliberately changed contracts. A passing fixture test is
not native beta gameplay acceptance.

## Optional custom visuals

Saved-deployable actor identity and integral machine emitters have independent
optional Harmony owners. Writable native arguments/results/fields are accepted
only for explicitly reviewed bindings, with exact element types and mutable
fields. Five additional fixtures cover this contract. If a legacy custom mesh
or its native emitter hook is unavailable, register the untouched donor clone
under the existing actor ID. Visual generation errors are isolated before
registration, rather than aborting faction, machine or campaign content.
Native custom Unity 6 visual resources still require an implementation and
headed proof. These guards do not claim to repair the new visual format.
