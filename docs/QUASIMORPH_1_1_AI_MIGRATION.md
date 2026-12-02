# Quasimorph 1.1 AI migration checkpoint

Target: Artificial Idiot open beta, Steam build 26977824 (2026-11-27).
Source baseline: bdebe7d6afd8710f2514a11d8e1f5a5281051a3b.

The previously verified Core30 installation was build 25651594, Unity 2022.3.62.
The repeated beta discovery request 46810490782 did not locate beta assemblies.
Do not describe a build against that installation as Quasimorph 1.1-compatible.

This change gives each custom combat role its own native AI preset derived from
the actual loaded donor. Chaos creatures preserve the existing preset IDs and
legacy sleep/attack overrides. Other roles inherit the donor values unchanged.
Missing or changed legacy properties produce explicit diagnostics rather than
invented mappings. New beta configuration properties, if present in the donor,
are preserved by cloning; no new beta-specific behavioral values are assigned.

Native 1.1 compilation, new AI tier/action mappings, squad combat states,
bestiary discovery, allied direct orders, targeting, controller support,
campaign compatibility and Unity asset loading remain to be verified against
the beta itself. Preserve the public release until those checks are complete.

Runner evidence: Dens-Mortis run 46810490782, attempt 1, native build receipt.
