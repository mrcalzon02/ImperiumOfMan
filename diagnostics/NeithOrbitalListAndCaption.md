# Neith orbital list and caption correction

Owner report, 2026-11-28: selecting Neith shows a raw SPACEOBJECT.IOMNEITH.O... heading and Neith is indented beneath Saturn, after Hyperion. The map identifies Venus in the route view. The exact installed mod revision was not provided.

Source inspection at 176e2b8220e98221e0e52d3217646ec30aa1ba6e: the record already has ParentId = "venus", the scene clone uses the native Venus satellite Havoc, and the clone is added to the Venus group. However the global SpaceObjects array appended Neith after all native objects, consistent with the reported list ordering. Insert Neith after the final existing Venus or Venus-satellite entry instead, retaining the native ordering of all other objects. The new translation aliases provide compact names for custom body orbit captions without overwriting existing keys. The complete raw localization key is clipped in the screenshot; .orbit and .orbitname are compatibility candidates, not a confirmed native lookup.

Do not change existing body/station IDs, station ownership, save schema, travel timing, or orbit geometry. No package/version claims: this is a source-only candidate.

Required native acceptance:
- Inspect the current orbital list builder and header localization consumer; verify it uses the corrected order and one of the supplied keys, or adapt to the actual consumer.
- Load a disposable existing save and a new campaign on the headed runner. Expand/inspect Venus and Saturn. Neith must appear only under Venus, with its own orbit and seed vault; no changes to native moons or outer-fringe bodies.
- Verify that the top-right orbit header and travel destination caption render real text and fit at the reported wide aspect ratio; verify selection, travel arrival and save/reload at Neith.
- Compile with the installed Quasimorph references, then integrate into the coordinated candidate before any Workshop publication.
