# Quasimorph 1.1 beta integration — framework and bestiary checkpoint

Base: 6ed566bbeb4516395179f7b396c30374eb28e283. Native run 46956755745 reached a single compiler
error CS1705: UnityEngine.ImageConversionModule requires netstandard 2.1,
while the project target net48 resolves netstandard 2.0. All 20 optional-hook
contract fixtures passed.

Select netstandard2.1 when the two inspected Unity 6 split modules are
present, otherwise retain net48. The build can explicitly specify its
target framework. The beta compiler target is not a requirement on the
stable installation. Each compiled DLL still requires native runtime proof;
do not assume the beta DLL can be deployed to the older game.

Native beta CreatureSystem.GetBestiaryVisibility accepts a string "false"
to remove exclusion. Set it only on the mod's hostile Imperial and Chaos
combat role records when that writable property exists. Leave utility ally
roles and all vanilla donor records unchanged. Native kills, unlock thresholds,
boss flags and discovered entries remain authoritative. Add descriptions for
the eleven Chaos entities at the native monster.<id>.desc fallback key, with
no new mandatory game API. Actual bestiary appearance remains unverified.

The inspected beta uses ActorVisualData and ActorAnimationResources, with
native Addressables. Custom model porting and lossless machine recovery
remain outstanding; the established donor/packed-state fallbacks are retained.
