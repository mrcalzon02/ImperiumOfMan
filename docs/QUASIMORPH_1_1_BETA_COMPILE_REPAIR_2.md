# Quasimorph 1.1 beta integration — native compile repair 2

Base 29e229810fc7d13c81d801d9a181d32f9c34a5b6. Runner 46948915371 verified beta build 26977824 and 15 passing hook fixtures.
The second native compile reached errors in actor skin storage, machine state
setters, TMP wrapping and Unity assembly references.

- Legacy actor mesh and skin storage now share a checked reflective adapter.
  On the beta's Addressables-based ActorDescriptor.Visual path, cloned donor
  visuals remain intact. Authored geometry is retained; a native ActorVisualData
  adapter is still needed for custom models.
- Text wrapping uses the supported enum when present, then the stable boolean,
  then native defaults. Unity 6 mathematics and URP 2D references are conditional.
- Recovered machines retain their packed state. If the native inventory/effects
  setters are absent, packing is unavailable, and deployment of existing
  state-bearing packages is blocked before the native item consumption path.
  Fresh and crafted packages without saved state remain usable. No guessed
  direct replacement of CreatureData fields.
- Phobos reinforcement accepts the inspected beta DebugData SpawnFixedGroup
  signature with native optional defaults, and the previous debug-data type.
  The fringe garrison hook recognizes both debug types.
- Native beta StartFollowing, WaitTransferAtElevator, and DefenseOnly still exist.
  Existing guarded ally/defense adapters can use them; native order UI membership
  and bestiary appearance still require runtime proof.

Native compilation and headed gameplay have not yet passed for this candidate.
