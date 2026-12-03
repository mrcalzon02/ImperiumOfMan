# Mission-entry ABI repair — 1.1.21.0

Observed on public Steam build 25651594, runner session 47033174362-1.
The first fatal exception is MissingMethodException in DungeonBuilder.Populate_Patch4,
calling ItemOnFloorSystem.SpawnItem(ItemsOnFloor, MapGrid, BasePickupItem,
CellPosition, float, bool, bool). GameCamera.LateUpdate null references follow.
The runtime had no save locks. Native audit 47034248118-1 inspected 15 installed
assemblies; Imperium alone contained the seven-argument member reference, five sites.

Public native API exposes six arguments; the beta-built package referenced seven.
All five four-source-argument calls now invoke a checked runtime binding and use
the actual native optional defaults, instead of embedding branch-specific IL.
Sites: ChaosSupplyCaches, ImperialRationLoot, CarryOrDropClassItem,
DropCorpseInventory, DeliverSupplies. If the overload is missing or ambiguous,
the optional cache/ration, recovery/reclaim, corpse-raising and supply delivery
features are gated before changing items; native dungeon generation continues.

Portable fixtures exercise both overload shapes, exact item identity, native
defaults and rejected signatures. Candidate PE metadata audit rejects any
direct ItemOnFloorSystem.SpawnItem MemberRef. Neither compilation nor those
fixtures substitute for public and beta native mission-entry verification.
Do not publish until the relevant actual gameplay run passes.
