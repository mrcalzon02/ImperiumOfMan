# Textured world-map stations

Nine models from the original supplied construction kit are now committed as ICM1 mesh resources and 512 × 256 texture atlases. Quantized OBJ coordinates and triangle index fingerprints match all nine originals. UVs on rock facets were reprojected and surface materials redrawn with coherent panel seams, louvers, windows, metal bands, bolts, cracks and corrosion. The geometry is preserved.

The map adapter is enabled by default. All sixteen custom fringe asteroid bodies use their assigned 3D meshes. Broadsword and Black Meridian are separate orbital models attached to the native Titan travel body; the Primaris industrial pattern is used for Havoc's orbital industrial facility. Foundry Primaris remains on the Mars surface and is not transformed into an orbital object. Existing native map interaction, station lists, ownership, portraits and travel remain unchanged. The two Titan station meshes and Havoc model are visual attachments, not newly registered travel destinations.

The adapter uses the principal native body renderer, fits to native bounds, clones a textured material and enables mipmaps to preserve small-scale readability. Resource failure retains the original visuals and logs an explicit warning. Disable all custom world-map models by placing an empty file named `disable-station-world-art.txt` in the mod content directory.

Source regeneration: `node tools/station-art/build-world-map-kit.cjs .`. The source emits the nine meshes, texture files, and an offline contact-sheet render. See `world-map-geometry-receipt.json` for geometry checks. No new location-card artwork was introduced.

Native compile and headed rendering verification are required. The exact resource commit is cb1948dfa6b120b904a96a8b4a12f8fe08cc7acc. Confirm mesh orientation, shader compatibility, bounds and visibility at both zoom levels, each native selection and station travel, then save/reload and inspect vanilla donor asteroids. Offline render is not an in-game screenshot.


## 1.1.15 candidate status

The combined 1.1.15 source compiled against installed native references with zero warnings/errors and was installed locally with verified runtime file hashes. Actual in-game asteroid and orbital-model screenshot verification remains outstanding; do not confuse the offline contact sheet with the game renderer.
