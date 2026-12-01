# System Map, Asteroids and Overdrive

## World map and travel

Open the native System Map from the space view (default M). Select the planet or orbital destination, then use the game's normal route estimate, travel action and station list. Custom 3D visuals do not create extra travel destinations, change orbit distances, alter ownership or replace mission interiors. Neith's native travel body belongs to Venus orbit.

### Overdrive (1.1.14 and later)

Use the **OVERDRIVE** minus/plus controls before leaving: ×1.0 to ×2.0 in 0.1 steps. The neutral setting preserves native travel time; the modified duration is native travel hours divided by the chosen multiplier. The panel displays engine heat. Faster departures generate heat, capped at capacity; after arrival, advance game time in the space view until cooled. The code uses 1,000 heat units capacity, two units per neutral travel hour per 0.1 increase, and 100 units cooling per game hour. Trade shuttles and travel within Bramfatura are excluded. Supported competing travel mods take precedence. Turn it off in MCM **IOM - Interface → Campaign tools → Overdrive** and restart. [Native integration](https://github.com/mrcalzon02/ImperiumOfMan/blob/f3fd9642031379951f5b2fc0f563371f1a4db5c3/src/Plugin.Overdrive.cs).

## Custom station and asteroid models

Nine original 3D geometries were preserved and assigned new 512 × 256 texture atlases. All sixteen fringe asteroid bodies have an explicit model assignment. The meshes are fitted to the principal native body renderer; the new textures use mipmaps and trilinear filtering. Native colliders, navigation and station lists remain authoritative.

| Orbit | Outpost | World-map model |
|---|---|---|
| First crossing | Ashmouth Anchorage | Bonded Tank Farm |
| First crossing | Wakescar Listening Post | Picket & Relay |
| First crossing | Blackglass Relay | Picket & Relay |
| First crossing | Copper Jaw Breakers | Imperial Extraction |
| Middle fringe | Slag Vigil Foundry | Chaos Soulforge |
| Middle fringe | Salt Cairn Archive | Habitation Enclave |
| Middle fringe | Sump Choir Cages | Fractured Shrine |
| Middle fringe | Stone Debt Bonded Hold | Bonded Tank Farm |
| Far fringe | Bleached Mast Choir | Picket & Relay |
| Far fringe | Blood Toll Gate | Picket & Relay |
| Far fringe | Kedge Recovery Post | Bonded Tank Farm |
| Far fringe | Cinder Lock Furnace | Chaos Soulforge |
| Outermost belt | Blue Ruin Observatory | Habitation Enclave |
| Outermost belt | Sable Mile Redoubt | Picket & Relay |
| Outermost belt | Hound's Rest Kennels | Habitation Enclave |
| Outermost belt | Ebon Crown Gate | Picket & Relay |

Broadsword Station uses the Imperial Phalanx-pattern fortress, Black Meridian uses its Chaos orbital model, and Havoc uses the Primaris industrial pattern. Broadsword and Black Meridian are separate visual attachments to Titan; Havoc retains its existing travel body. Foundry Primaris remains a Mars surface location.

**Asset render, not a game screenshot:**

![Nine textured world-map assets](https://raw.githubusercontent.com/mrcalzon02/ImperiumOfMan/f3fd9642031379951f5b2fc0f563371f1a4db5c3/media/StationArt/world-map-texture-review.png)

[Geometry and asset documentation](https://github.com/mrcalzon02/ImperiumOfMan/blob/f3fd9642031379951f5b2fc0f563371f1a4db5c3/media/StationArt/README.md) · [Model assignment source](https://github.com/mrcalzon02/ImperiumOfMan/blob/f3fd9642031379951f5b2fc0f563371f1a4db5c3/src/Plugin.StationArtPreview.cs) · [Geometry checks](https://github.com/mrcalzon02/ImperiumOfMan/blob/f3fd9642031379951f5b2fc0f563371f1a4db5c3/media/StationArt/world-map-geometry-receipt.json).

The adapter defaults to enabled. If necessary, an empty `disable-station-world-art.txt` file in the mod content directory disables these models after restart without changing saves. Missing or incompatible resources retain native visuals and log a warning.

## Raid minimap

The raid minimap is a separate feature from the system map. Open it with the native map key/button. The 1.1.15 correction handles custom tile indices that exceed the native minimap icon atlas, preserving native fog of war, objective, player and elevator markers. It also retains the previous input-handling correction. Native compile passed; live rendering on Imperial, Chaos and control locations remains unverified.

## Validation status

The combined 1.1.15 build compiled, was installed locally with verified runtime files, and was published to Steam. The textured geometry and assignment tables are committed, but actual in-game screenshot proof of the custom asteroid renders is still outstanding. The contact sheet above is not presented as such proof.

[Home](https://github.com/mrcalzon02/ImperiumOfMan/wiki/Home) · [Recent changes](https://github.com/mrcalzon02/ImperiumOfMan/wiki/Recent-Changes) · [Combined source](https://github.com/mrcalzon02/ImperiumOfMan/commit/f3fd9642031379951f5b2fc0f563371f1a4db5c3)


### Orbital camera correction under test

Real native arrival at Ashmouth and Slag Vigil was demonstrated with the unpublished 1.1.16 candidate. The textures bound, but the rocks were tiny or off camera. 1.1.17 separates each rock's large-scale rail from a distinct native close-orbit ring centered on that actual asteroid. Normal flight camera screenshots after native travel, not system-map markers or model contact sheets, are the required proof. The repair is not yet published or visually accepted.
