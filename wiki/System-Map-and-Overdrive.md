# System Map, Asteroids and Overdrive

## World map and travel

Open the native System Map from the space view (default M). Select the planet or orbital destination, then use the game's normal route estimate, travel action and station list.

### Grouped stations in 1.1.22

The fringe now has four existing travel stops just beyond Saturn. Each stop serves four station locations.

| Travel stop | Station locations |
|---|---|
| Ashmouth | Ashmouth Anchorage, Wakescar Listening Post, Blackglass Relay, Copper Jaw Breakers |
| Slag Vigil | Slag Vigil Foundry, Salt Cairn Archive, Sump Choir Cages, Stone Debt Bonded Hold |
| Bleached Mast | Bleached Mast Choir, Blood Toll Gate, Kedge Recovery Post, Cinder Lock Furnace |
| Blue Ruin | Blue Ruin Observatory, Sable Mile Redoubt, Hound's Rest Kennels, Ebon Crown Gate |

Mars campaign destinations use **Argyre**, **Gloria**, **Red Tiangong**, and **Canaan Terminal** in the Mars region. Open the destination's station list after travelling to Mars or Phobos.

### Overdrive (1.1.14 and later)

Use the **OVERDRIVE** minus/plus controls before leaving: ×1.0 to ×2.0 in 0.1 steps. The neutral setting preserves native travel time; the modified duration is native travel hours divided by the chosen multiplier. The panel displays engine heat. Faster departures generate heat, capped at capacity; after arrival, advance game time in the space view until cooled. The code uses 1,000 heat units capacity, two units per neutral travel hour per 0.1 increase, and 100 units cooling per game hour. Trade shuttles and travel within Bramfatura are excluded. Supported competing travel mods take precedence. Turn it off in MCM **IOM - Interface → Campaign tools → Overdrive** and restart. [Native integration](https://github.com/mrcalzon02/ImperiumOfMan/blob/f3fd9642031379951f5b2fc0f563371f1a4db5c3/src/Plugin.Overdrive.cs).

## Custom station and asteroid models

Nine original 3D geometries were preserved and assigned new 512 × 256 texture atlases. The meshes are fitted to the principal native body renderer. The textures use mipmaps and trilinear filtering. The table records the 1.1.15 assignments before the fringe was consolidated.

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

Broadsword Station uses the Imperial Phalanx-pattern fortress, Black Meridian uses its Chaos orbital model, and Havoc uses the Primaris industrial pattern. In 1.1.18 these are separate regional approach destinations, as is Foundry Primaris. Foundry Primaris retains its Mars surface mission geography.

**Asset render, not a game screenshot:**

![Nine textured world-map assets](https://raw.githubusercontent.com/mrcalzon02/ImperiumOfMan/f3fd9642031379951f5b2fc0f563371f1a4db5c3/media/StationArt/world-map-texture-review.png)

[Geometry and asset documentation](https://github.com/mrcalzon02/ImperiumOfMan/blob/f3fd9642031379951f5b2fc0f563371f1a4db5c3/media/StationArt/README.md) · [Model assignment source](https://github.com/mrcalzon02/ImperiumOfMan/blob/f3fd9642031379951f5b2fc0f563371f1a4db5c3/src/Plugin.StationArtPreview.cs) · [Geometry checks](https://github.com/mrcalzon02/ImperiumOfMan/blob/f3fd9642031379951f5b2fc0f563371f1a4db5c3/media/StationArt/world-map-geometry-receipt.json).

The adapter defaults to enabled. If necessary, an empty `disable-station-world-art.txt` file in the mod content directory disables these models after restart without changing saves. Missing or incompatible resources retain native visuals and log a warning.

## Raid minimap

The raid minimap is a separate feature from the system map. Open it with the native map key/button. The 1.1.15 correction handles custom tile indices that exceed the native minimap icon atlas, preserving native fog of war, objective, player and elevator markers. It also retains the previous input-handling correction. Native compile passed; live rendering on Imperial, Chaos and control locations remains unverified.

## Validation status

The combined 1.1.15 build compiled, was installed locally with verified runtime files, and was published to Steam. The 1.1.18 headed test subsequently returned actual native orbital screenshots of both fringe asteroid bases and the independent Foundry Primaris and Havoc approaches. The contact sheet above is offline asset art, not gameplay proof.

[Home](https://github.com/mrcalzon02/ImperiumOfMan/wiki/Home) · [Recent changes](https://github.com/mrcalzon02/ImperiumOfMan/wiki/Recent-Changes) · [Combined source](https://github.com/mrcalzon02/ImperiumOfMan/commit/f3fd9642031379951f5b2fc0f563371f1a4db5c3)


### Orbital camera correction under test

Real native arrival at Ashmouth and Slag Vigil was demonstrated with the unpublished 1.1.16 candidate. The textures bound, but the rocks were tiny or off camera. 1.1.17 separates each rock's large-scale rail from a distinct native close-orbit ring centered on that actual asteroid. Normal flight camera screenshots after native travel, not system-map markers or model contact sheets, are the required proof. The later 1.1.18 candidate passed the stricter native framing test.


## Historical 1.1.18 station approaches and flight models

The mod adds distinct, independently selectable approach bodies around Mars, Venus and Titan. Each has a regional motion rail beyond the native local orbital envelopes, an independent close ship orbit, and a textured station model lowered relative to the world anchor. The native camera uses consistent world-space coordinates for its automatic target; manual rotation remains available.

| Region | Facility | Approach body |
|---|---|---|
| Mars | Foundry Primaris | `iomFoundryPrimarisOrbit` |
| Mars | Cinder Basin Mine | `iomCinderBasinMineOrbit` |
| Mars | Hesperia Fabrication | `iomHesperiaFabricationOrbit` |
| Mars | Vallis Growworks | `iomVallisGrowworksOrbit` |
| Mars | Phobos Station | `iomPhobosOrbit` |
| Mars | Hollow Signal Depot | `iomHollowSignalDepotOrbit` |
| Venus | Havoc Station | `iomHavocOrbit` |
| Venus | Veiled Gate | `iomVeiledGateOrbit` |
| Venus | Neith Seed Vault | `iomNeith` (existing ID) |
| Titan | Broadsword Station | `iomBroadswordOrbit` |
| Titan | Black Meridian | `iomBlackMeridianOrbit` |

Select the named approach on the System Map and use normal travel. Existing native planets, moons, and installations remain separate. Station IDs, recipes, stock, owners, and mission templates are retained; surface sites still have their original planetary missions. Existing saves are migrated only when a station has its exact known previous body ID. A ship already at the old planet remains there, and must depart normally. Titan approaches remain in Saturn's native logical neighbour region.

The art uses existing textured model patterns rather than introducing new asset types. The height offset is 28% of model span below the body anchor in world Y. This is a visual change, not a change to the actual orbit coordinate or collision radius. The new approach rails change the available travel destinations and regional route lengths. 

**Verification:** 1.1.17 completed real travel to both fringe asteroid locations and rendered quest cards; its models were still near the flight camera edge, and a test selected the already-selected quest because its numbered card caption differed from the unnumbered inspector title. 1.1.18 corrects these issues in source. Native build and headed acceptance passed. The actual station geometry was approximately 5.79 scene units below the body anchor at all four tested arrivals, with each model centered in the normal flight view. The tested package has been published to Steam and the remote content change verified.



## Historical 1.1.19 compact Saturn fringe

The sixteen fringe bases remain beyond Saturn, not in the inner system. The proposed rails are based on Saturn's actual native solar motion ring and the occupied native and custom installation envelope around Saturn, including the Titan approaches. Four compact exterior lanes share Saturn's angular rate, with approximately two local ship-orbit radii plus clearance between adjacent lanes and stations. The map uses those same solar ring scale factors. The existing asteroid IDs, station IDs, mission order, faction adjacency and local flight presentation remain unchanged; old fringe orbital phases are aligned to the new layout during normal load. Normal native interplanetary travel to Saturn is not shortened by this relocation, and Overdrive is unchanged. Native compilation passed. Native travel estimates, real arrivals, map visibility and clearance remain pending headed verification. [Patch notes](https://github.com/mrcalzon02/ImperiumOfMan/blob/main/docs/releases/PATCH_NOTES_1.1.19.md).
