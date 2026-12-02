# Quasimorph 1.1 beta integration — native compile repair 1

Verified runner build 26977824, beta branch, Unity 6000.6.0.16251117.
Run 46830874645: all 15 contract fixtures passed; native compilation failed on
removed PackedActorMesh, MeshFrameData and DungeonGeneratedDebugData types.

This batch removes those compile-time dependencies. The stable actor builder
uses a checked reflective adapter for the exact legacy mesh format. When that
format is absent, retain the original donor actor, skin, and animation under
the existing custom actor ID. Custom authored meshes are not deleted; the
Unity 6-specific model implementation remains outstanding.

The extra Phobos reinforcement uses only the reviewed legacy native spawn
contract. The base game's own control waves remain authoritative. Fringe
garrison selection accepts the exact reviewed signature with or without the
removed debug argument. Unknown signatures skip these supplemental hooks.
Do not consider the beta compiled or its campaigns verified until the next
native build and headed run return evidence.

Beta AI fields ItemChance, DangerAvoidanceDamageThreshold, SearchRadius and
BestiaryTier already inherit the native donor values through role preset
cloning; no guessed bestiary tier IDs or numeric balance overrides.
