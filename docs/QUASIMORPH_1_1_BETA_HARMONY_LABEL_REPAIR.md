# Native beta compile repair — Harmony instruction metadata

Run 46971170741 compiled with the intended netstandard2.1 target. All 20
portable compatibility fixtures passed. The remaining four CS7069 errors
came from the single minimap transpiler line accessing Harmony's generic
Label collection, whose element is defined in the installed Mono mscorlib.

Read the existing Harmony labels and exception-block collections via
reflection and System.Collections.ICollection instead of referencing
the Mono-specific Label element type. Keep the exact five-site matching
contract and refuse any uninspectable, branched or protected instruction.
No change to terrain, exploration, save data or native minimap marker logic.

The beta compile has not yet been rerun for this revision. The prior
MSB3277 System.IO.Compression warning remains recorded; do not treat it
as a proven runtime defect or ship framework assemblies with the mod.
