using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using MGSC;
using UnityEngine;
using Object = UnityEngine.Object;

namespace ImperiumOfMan
{
    public static partial class Plugin
    {
        private const string FringeIdPrefix = "iomFringe";
        private const int OutpostsPerOrbit = 4;
        private static readonly string[] FringeBodyDonors = ["vesta", "geist", "interamnia", "hygeia"];
        private const int FringeOrbitCount = 4;
        private const float FringeOrbitalClearance = 18f;
        private static readonly float[] FringeOrbitScales = new float[FringeOrbitCount];
        private static double _fringeSlotPhaseSpacing;

        // The region remains beyond Saturn. Compact the exterior solar rails
        // and keep all 16 rocks in a co-moving frontier sector, rather than
        // multiplying a distant orbit by 1.8 through 3.1.
        private static double FringePhase(double saturnProgress, int slot)
        {
            double phase = saturnProgress + (slot - (OutpostsPerOrbit - 1) * .5d) * _fringeSlotPhaseSpacing;
            return (phase % 1d + 1d) % 1d;
        }

        private static (float Min, float Max) FringeRingRadii(OrbitRing ring, SpacemapContainer container)
        {
            // Evaluate the native ellipse in its own world-root-local frame,
            // including the Z component that GetMaxOrbitRadius omits.
            var center = ring.transform.parent == null ? ring.transform.position :
                ring.transform.position - container.WorldRoot.position;
            float min = float.PositiveInfinity, max = 0f;
            for (int i = 0; i < 256; i++)
            {
                float radius = (ring.Evaluate(i / 256f) - center).magnitude;
                min = Mathf.Min(min, radius);
                max = Mathf.Max(max, radius);
            }
            return (min, max);
        }

        private static float FringeRegionExtent(SpaceObject body, List<OrbitRing> rings,
            SpacemapContainer container, HashSet<SpaceObject> visited)
        {
            if (!visited.Add(body)) return 0;
            float extent = Mathf.Max(FringeRingRadii(body.OrbitRing, container).Max,
                BodyMeshSpanAtFullScale(body) * .5f);
            // Include native Saturn moons and their independently attached
            // stations (including the 1.1.18 Titan approaches).
            foreach (var rail in rings.Where(r => r._orbitalUsers != null &&
                r.transform.parent == body.transform))
            {
                foreach (var satellite in rail._orbitalUsers.OfType<SpaceObject>())
                {
                    if (satellite == body || satellite.ID.StartsWith(FringeIdPrefix, StringComparison.Ordinal))
                        continue;
                    extent = Mathf.Max(extent, FringeRingRadii(rail, container).Max +
                        FringeRegionExtent(satellite, rings, container, visited));
                }
            }
            return extent;
        }

        private sealed class FringeOutpost(string id, string rock, string station, string code, string faction,
            string template, string description)
        {
            internal readonly string Id = FringeIdPrefix + id;
            internal string Body => Id + "Rock";
            internal readonly string Rock = rock;
            internal readonly string Station = station;
            internal readonly string Code = code;
            internal readonly string Faction = faction;
            internal readonly string Template = "orbit_" + template;
            internal readonly string Description = description;
        }

        // Entries are grouped by orbit, from the first rocks beyond Saturn to the outermost belt.
        private static readonly FringeOutpost[] FringeOutposts =
        [
            new("Ashmouth", "Ashmouth", "Ashmouth Anchorage", "ASH", "CattaramFeral", "Spaceport",
                "A single anchorage cut into an ash-dark rock on the first crossing beyond Saturn."),
            new("Wakescar", "Wakescar", "Wakescar Listening Post", "WAK", "RonFeral", "Router",
                "A listening post buried in an old collision scar. Its receivers track passing drives."),
            new("Blackglass", "Blackglass", "Blackglass Relay", "BLG", "UnchainedBelt", "Router",
                "An unattended tracking mast turned into a paid listening post by Belt salvagers."),
            new("CopperJaw", "Copper Jaw", "Copper Jaw Breakers", "CPJ", "ScrivnusFeral", "Industrial",
                "A breaker yard hangs between two copper-colored ridges. It has room for one working berth."),
            new("SlagVigil", "Slag Vigil", "Slag Vigil Foundry", "SLV", "FlaurosFeral", "Industrial",
                "The small foundry below the docking spindle supplies the reclaimers with frame stock."),
            new("SaltCairn", "Salt Cairn", "Salt Cairn Archive", "SCA", "RonFeral", "Lab",
                "A sealed archive drilled through a bank of salt and black ice."),
            new("SumpChoir", "Sump Choir", "Sump Choir Cages", "SUM", "DuggurFeral", "Station",
                "Duggur's cage deck occupies one old coolant station in a hollow asteroid."),
            new("StoneDebt", "Stone Debt", "Stone Debt Bonded Hold", "SDB", "CattaramFeral", "Spaceport",
                "A bonded hold where a single crane lifts sealed levies into passing barges."),
            new("BleachedMast", "Bleached Mast", "Bleached Mast Choir", "BMC", "OlirnaFeral", "Router",
                "A long-range transmitter protrudes from the face of this white rock."),
            new("BloodToll", "Blood Toll", "Blood Toll Gate", "BTG", "GannixFeral", "Military",
                "A single gun deck commands the gap between two slow fields of debris."),
            new("Kedge", "Kedge", "Kedge Recovery Post", "KRP", "CoreWard", "Spaceport",
                "CoreWard keeps a condemned hull moored alongside its solitary salvage office."),
            new("CinderLock", "Cinder Lock", "Cinder Lock Furnace", "CLF", "UrFeral", "Industrial",
                "Heat leaks through the rock around a compact furnace and its assembly bay."),
            new("BlueRuin", "Blue Ruin", "Blue Ruin Observatory", "BRO", "ShartamakhumFeral", "Lab",
                "The little observatory uses mirrors embedded in blue ice to read the outer crossings."),
            new("SableMile", "Sable Mile", "Sable Mile Redoubt", "SMR", "ScrivnusFeral", "Military",
                "A meeting chamber sits behind the only defended docking collar on the rock."),
            new("HoundsRest", "Hound's Rest", "Hound's Rest Kennels", "HRK", "OlirnaFeral", "Station",
                "A former waystation houses pens for the hounds that guard the final approach."),
            new("EbonCrown", "Ebon Crown", "Ebon Crown Gate", "ECG", "OlirnaFeral", "Military",
                "A gate station at the last charted berth. Its collar can shut the outer crossing.")
        ];

        private sealed class FringeHost(string faction, string bramfatura, string trooper, string veteran, string specialist)
        {
            internal readonly string Faction = faction;
            internal readonly string Bramfatura = bramfatura;
            internal readonly string Trooper = trooper;
            internal readonly string Veteran = veteran;
            internal readonly string Specialist = specialist;
            internal string Table => "iom_fringe_" + Faction;
        }

        private static readonly Dictionary<string, FringeHost> FringeHosts = new FringeHost[]
        {
            new("CattaramFeral", "Cattaram", "cattaram_servitor", "cattaram_knight", "cattaram_pact_elemental"),
            new("RonFeral", "Ron", "ron_slave", "ron_shade", "ron_knight"),
            new("ScrivnusFeral", "Scrivnus", "scrivnus_servitor", "scrivnus_knight", "scrivnus_terror"),
            new("FlaurosFeral", "Flauros", "flauros_pact_zombie", "flauros_servitor", "flauros_knight"),
            new("DuggurFeral", "Duggur", "moon_slave", "moon_servitor", "moon_knight"),
            new("OlirnaFeral", "Olirna_Awakened", "olirna_monk", "olirna_imp", "olirna_mastiff"),
            new("GannixFeral", "Gannix", "venus_slave", "venus_acolyte", "venus_jaguar_knight"),
            new("UrFeral", "Ur_Awakened", "mars_support", "mars_knight", "mars_battle_gun"),
            new("ShartamakhumFeral", "Shartamakhum", "mercury_slave", "mercury_spellsword", "mercury_knight")
        }.ToDictionary(host => host.Faction);

        private static void RegisterFringeOutposts(StationRecord stationDonor, StationBarterRecord depot, StationBarterRecord forge)
        {
            int saturnNeighbour = Data.SpaceObjects.GetRecord("saturn").RootNeighbourIndex;
            foreach (FringeHost host in FringeHosts.Values)
            {
                AddUnit(host.Trooper, 1, 1, 2, 100);
                AddUnit(host.Veteran, 2, 1, 2, 175);
                AddUnit(host.Specialist, 4, 1, 1, 240);

                void AddUnit(string member, int tier, int min, int max, int points)
                {
                    if (Data.MobClasses.GetRecord(member) == null)
                    {
                        throw new InvalidOperationException("Fringe host " + host.Faction + " is missing " + member);
                    }
                    var unit = CreateUnitDrop(tier, min, max, points, leader: member, member: host.Trooper);
                    unit.AllowedFactions = [host.Faction];
                    Registrations.Add(() => Data.LocationUnitDrop.AddRecord("units_" + host.Table, unit));
                }
            }

            for (int index = 0; index < FringeOutposts.Length; index++)
            {
                FringeOutpost post = FringeOutposts[index];
                string donor = FringeBodyDonors[index % OutpostsPerOrbit];
                var body = new SpaceObjectRecord
                {
                    Id = post.Body,
                    Available = true,
                    SpaceObjectType = SpaceObjectType.Planet,
                    RootNeighbourIndex = saturnNeighbour + 1 + index / OutpostsPerOrbit,
                    ContentDescriptor = Data.SpaceObjects.GetRecord(donor).ContentDescriptor
                };
                string portraitId = "spaceobject_" + post.Body;
                StageRecord(Data.Portraits, portraitId, new ConfigTableRecord
                {
                    Id = portraitId,
                    ContentDescriptor = Data.Portraits.GetRecord("spaceobject_" + donor).ContentDescriptor
                });
                string type = post.Template switch
                {
                    "orbit_Military" => "Military",
                    "orbit_Industrial" => "Industrial",
                    "orbit_Lab" => "Lab",
                    _ => "SpaceStation"
                };
                string bramfatura = FringeHosts.TryGetValue(post.Faction, out var host) ? host.Bramfatura : "No_Bramfatura";
                RegisterStation(stationDonor, type == "Industrial" ? forge : depot, post.Id, post.Body, type,
                    receipt: null, powerGain: 0, techLevelGain: 0, uncapturable: true, missionTemplateId: post.Template,
                    bramfaturaId: bramfatura, initialPopulation: 1200, maxPopulation: 3600, captureChance: 0f,
                    newSpaceObject: body, corpReceipts: ["growth_basic"], initialOwner: post.Faction);
                Registrations.Add(() =>
                {
                    TranslationPatch.AddFringeBody(post.Body, post.Rock, post.Description);
                    TranslationPatch.AddStation(post.Id, post.Station, post.Code, "Fringe outpost", post.Description);
                });
            }
        }

        [HarmonyPatch(typeof(ItemDropSystem), nameof(ItemDropSystem.AddNewItemsAtStation))]
        private static class FringeQuartermasters
        {
            // Native feral factions have no trade stock. Ordinary stock generation resumes after a claim.
            private static bool Prefix(Station station) =>
                !station.Id.StartsWith(FringeIdPrefix, StringComparison.Ordinal) || !FringeHosts.ContainsKey(station.OwnerFactionId);
        }

        [Hook(ModHookType.AfterSpaceLoaded)]
        public static void RestoreFringeOutpostsOnLoad(IModContext context)
        {
            if (Data.Stations.GetRecord(FringeOutposts[0].Id) == null)
            {
                return;
            }

            var state = context.State;
            var stations = state.Get<Stations>();
            var factions = state.Get<Factions>();
            var factory = state.Get<StationFactory>();
            bool added = false;
            foreach (FringeOutpost post in FringeOutposts)
            {
                if (stations.Get(post.Id, logMissing: false) != null || stations.DeletedStationsIds.Contains(post.Id))
                {
                    continue;
                }
                Station station = factory.Create(post.Id);
                StationSystem.RefreshConsumableItems(state.Get<ItemsPrices>(), state.Get<MagnumProgression>(), factions, station);
                stations.Values.Add(station);
                added = true;
            }
            if (added)
            {
                var cache = state.Get<FactionCachedData>();
                CacheSystem.CacheStationNeighbours(cache, stations);
                CacheSystem.CacheStationOwners(cache, stations);
            }
        }

        // A SpaceObject's OrbitRing is the *ship's local orbit*, not the
        // astronomical rail that moves the body. The native camera looks at
        // ship.Orbit.transform.parent.localPosition. Sharing the wide rail
        // made the ship enter an orbit around Saturn's centre rather than the
        // destination rock even though native arrival/mission IDs were correct.
        // Keep the existing wide rail and body progress for system travel,
        // but give each asteroid a native close-orbit ring centered on itself.
        private static float BodyMeshSpanAtFullScale(SpaceObject body)
        {
            var filter = FindStationWorldRenderer(body);
            if (filter == null) return 0;
            Vector3 relative = Vector3.one;
            for (var t = filter.transform; t != body.transform; t = t.parent)
            {
                if (t == null) return 0;
                var scale = t.localScale;
                relative = Vector3.Scale(relative, new Vector3(Mathf.Abs(scale.x), Mathf.Abs(scale.y), Mathf.Abs(scale.z)));
            }
            return MaxSpan(filter.sharedMesh.bounds) *
                Mathf.Max(relative.x, Mathf.Max(relative.y, relative.z)) * body.FullSizeScale;
        }

        private static OrbitRing CreateFringeCloseOrbit(SpaceObject body, SpaceObject reference)
        {
            var native = reference.OrbitRing;
            // Use the measured native planet's presentation ratio, not real-
            // world astronomical units. This is scene framing only. No changes
            // to the rock's heliocentric path, travel time or saved progress.
            float sourceSpan = BodyMeshSpanAtFullScale(reference);
            float bodySpan = BodyMeshSpanAtFullScale(body);
            if (sourceSpan > .0001f && bodySpan > .0001f &&
                !float.IsInfinity(sourceSpan) && !float.IsInfinity(bodySpan))
            {
                float targetSpan = sourceSpan * .55f;
                body._fullSizeScale *= Mathf.Clamp(targetSpan / bodySpan, .05f, 100f);
            }

            // Native ellipse evaluation is in world-root-local coordinates
            // and is independent of parent visual scale. Keep its parent
            // exactly the rock's transform so camera and ship rotation use
            // the actual destination's centre. Orbital rail updates precede
            // this local ring, so the ship follows the moving asteroid.
            var close = Object.Instantiate(native, body.transform, false);
            close.name = body.name + " close orbit";
            close.transform.localPosition = Vector3.zero;
            close.transform.localRotation = Quaternion.identity;
            close.transform.localScale = Vector3.one;
            close._orbitalUsers = [];
            close._priority = int.MinValue + 32;
            var ellipse = close.EllipseGenerator;
            ellipse.SetScales(native.EllipseGenerator.XYScale * .65f,
                native.EllipseGenerator.ZScale * .65f);
            ellipse.CalculateEllipse();
            body._orbit = close;
            body._origXYScale = ellipse.XYScale;
            body._origZScale = ellipse.ZScale;
            body._isIgnoreScaleResize = false;
            Debug.Log("[IOM station art] Local orbital presentation " + body.ID +
                " / mesh span " + BodyMeshSpanAtFullScale(body) +
                " / reference span " + sourceSpan +
                " / radius " + close.GetMaxOrbitRadius() +
                " / full scale " + body.FullSizeScale +
                " / center " + close.transform.parent.name);
            return close;
        }

        [HarmonyPatch(typeof(SpaceObjects), nameof(SpaceObjects.FillWithContent))]
        private static class FringeStarmap
        {
            // The regional station prefix runs first, so Saturn's existing
            // installation envelope includes both native and modded bodies.
            [HarmonyPriority(Priority.Last)]
            private static void Prefix(ref SpaceObject[] spaceObjects)
            {
                if (Data.SpaceObjects.GetRecord(FringeOutposts[0].Body) == null ||
                    spaceObjects.Any(body => body.ID == FringeOutposts[0].Body))
                {
                    return;
                }

                var container = SingletonMonoBehaviour<SpacemapContainer>.Instance;
                var asteroids = spaceObjects.Where(body => FringeBodyDonors.Contains(body.ID)).ToDictionary(body => body.ID);
                var saturn = spaceObjects.First(body => body.ID == "saturn");
                // Saturn.OrbitRing is the ship's close orbit, not Saturn's
                // heliocentric motion rail. Select the native ring that owns
                // Saturn's movement and clone its actual solar geometry.
                var closeOrbitReference = spaceObjects.First(body => body.ID == "mars");
                var bodies = new List<SpaceObject>(spaceObjects);
                var groups = new List<SpaceObjectGroup>(container.SpaceObjectGroups);
                var rings = new List<OrbitRing>(container.OrbitRings);
                var sourceRing = rings.SingleOrDefault(r => r._orbitalUsers != null &&
                    r._orbitalUsers.Contains(saturn));
                if (sourceRing == null || sourceRing == saturn.OrbitRing)
                    throw new InvalidOperationException("Missing native Saturn solar motion rail");
                var solar = FringeRingRadii(sourceRing, container);
                if (solar.Min <= .001f || sourceRing.OrbitLengthInMeters <= .001f ||
                    float.IsNaN(solar.Min) || float.IsInfinity(solar.Min))
                    throw new InvalidOperationException("Invalid native Saturn solar ellipse");
                float localRadius = closeOrbitReference.OrbitRing.GetMaxOrbitRadius() * .65f;
                float pitch = localRadius * 2f + FringeOrbitalClearance;
                float occupiedExtent = FringeRegionExtent(saturn, rings, container, new HashSet<SpaceObject>());
                // A complete ship orbit must fit beyond the occupied Saturn
                // envelope. Leave only one normal clearance, not a huge gap.
                float firstOffset = occupiedExtent + localRadius + FringeOrbitalClearance;
                _fringeSlotPhaseSpacing = pitch / sourceRing.OrbitLengthInMeters;
                for (int orbit = 0; orbit < FringeOrbitCount; orbit++)
                {
                    float offset = firstOffset + orbit * pitch;
                    float scale = 1f + offset / solar.Min;
                    FringeOrbitScales[orbit] = scale;
                    var ring = Object.Instantiate(sourceRing, sourceRing.transform.parent, false);
                    ring.name = "Saturn outer fringe " + (orbit + 1);
                    var ellipse = ring.EllipseGenerator;
                    ellipse.SetScales(sourceRing.EllipseGenerator.XYScale * scale, sourceRing.EllipseGenerator.ZScale * scale);
                    ellipse.CalculateEllipse();
                    ring._orbitalUsers = [];
                    rings.Add(ring);
                    Debug.Log("[IOM fringe] Compact Saturn belt " + (orbit + 1) +
                        " / native solar min " + solar.Min + " / occupied Saturn envelope " + occupiedExtent +
                        " / exterior offset " + offset + " / rail scale " + scale + " / slot pitch " + pitch);

                    for (int slot = 0; slot < OutpostsPerOrbit; slot++)
                    {
                        FringeOutpost post = FringeOutposts[orbit * OutpostsPerOrbit + slot];
                        var body = Object.Instantiate(asteroids[FringeBodyDonors[slot]], container.WorldRoot, false);
                        body.name = post.Rock;
                        body._id = post.Body;
                        // A shared angular rate keeps the entire compact sector
                        // beside Saturn throughout a campaign, not on the other
                        // side of the Sun after a few weeks of simulation.
                        body._relativeSpeedTarget = saturn;
                        body._relativeSpeedCoef = 1d;
                        body._normalizedOrbitSpeed = saturn.NormalizedSpeedPerSec;
                        body.Progress = FringePhase(saturn.Progress, slot);
                        body._fullSizeScale *= 0.75f;
                        body._inactiveSizeScale *= 0.75f;
                        // The wide ring owns the body's solar-system movement.
                        // Native travel reads body.OrbitRing to reach the
                        // small ring, whose parent is the actual asteroid.
                        ring.AddOrbitUser(body);
                        rings.Add(CreateFringeCloseOrbit(body, closeOrbitReference));
                        bodies.Add(body);

                        var group = new GameObject(post.Rock + " group").AddComponent<SpaceObjectGroup>();
                        group.transform.SetParent(container.WorldRoot, worldPositionStays: false);
                        group._spaceObjects = [body];
                        group._scaleMode = SpaceObjectGroup.ScaleMode.All;
                        groups.Add(group);
                    }
                }
                container._spaceObjectGroups = groups.ToArray();
                container._orbitRings = rings.OrderByDescending(ring => ring.Priority).ToArray();
                container._spaceObjects = bodies.ToArray();
                spaceObjects = container.SpaceObjects;
            }

            private static void Postfix(SpaceObject[] spaceObjects)
            {
                // Native FillWithContent has now restored saved phases. The
                // old 1.1.18 phases were on a different orbital layout, so
                // align only our frontier bodies before native ForceUpdate.
                // Station IDs, player location, inventory and campaign state
                // are untouched. Subsequent saves retain the same relative
                // arrangement because the rocks share Saturn's angular rate.
                if (_fringeSlotPhaseSpacing <= 0d) return;
                var saturn = spaceObjects.FirstOrDefault(b => b.ID == "saturn");
                if (saturn == null) return;
                for (int i = 0; i < FringeOutposts.Length; i++)
                {
                    var body = spaceObjects.FirstOrDefault(b => b.ID == FringeOutposts[i].Body);
                    if (body != null) body.Progress = FringePhase(saturn.Progress, i % OutpostsPerOrbit);
                }
            }
        }

        [HarmonyPatch(typeof(StarmapScreen), "OnEnable")]
        private static class FringeStarmapMarkers
        {
            private static void Prefix(ref UiOrbitUser[] ____orbitUsers, ref UIPlanetVisuals[] ____planetVisuals,
                TravelMetadata ____travelMetadata)
            {
                if (Data.SpaceObjects.GetRecord(FringeOutposts[0].Body) == null)
                {
                    return;
                }

                if (!____orbitUsers.Any(user => user.SpaceObjectId == FringeOutposts[0].Body))
                {
                    var saturnMarker = ____orbitUsers.First(user => user.SpaceObjectId == "saturn");
                    var nativeOrbit = saturnMarker._ellipseGenerator;
                    if (FringeOrbitScales.Any(scale => scale <= 1f)) return;
                    string donorId = FringeBodyDonors[0];
                    var donor = ____orbitUsers.First(user => user.SpaceObjectId == donorId);
                    var donorVisual = ____planetVisuals.First(visual => visual.SpaceObjectId == donorId);
                    var users = new List<UiOrbitUser>(____orbitUsers);
                    var visuals = new List<UIPlanetVisuals>(____planetVisuals);
                    for (int orbit = 0; orbit < FringeOrbitScales.Length; orbit++)
                    {
                        var ellipse = new GameObject("Saturn outer fringe map orbit " + (orbit + 1), typeof(RectTransform))
                            .AddComponent<UIEllipseGenerator>();
                        ellipse.transform.SetParent(nativeOrbit.transform.parent, worldPositionStays: false);
                        ellipse.XScale = nativeOrbit.XScale * FringeOrbitScales[orbit];
                        ellipse.YScale = nativeOrbit.YScale * FringeOrbitScales[orbit];
                        ellipse.EllipseSegments = nativeOrbit.EllipseSegments;
                        ellipse.CalculateEllipse();

                        for (int slot = 0; slot < OutpostsPerOrbit; slot++)
                        {
                            FringeOutpost post = FringeOutposts[orbit * OutpostsPerOrbit + slot];
                            var markerRoot = Object.Instantiate(donor.UserTransform, saturnMarker.UserTransform.parent, false);
                            markerRoot.anchorMin = saturnMarker.UserTransform.anchorMin;
                            markerRoot.anchorMax = saturnMarker.UserTransform.anchorMax;
                            markerRoot.name = post.Rock + " marker";
                            markerRoot.localScale *= 0.75f;
                            var marker = markerRoot.GetComponent<UiOrbitUser>() ?? markerRoot.gameObject.AddComponent<UiOrbitUser>();
                            marker._userTransform = markerRoot;
                            marker._spaceObjectId = post.Body;
                            marker._ellipseGenerator = ellipse;
                            users.Add(marker);

                            var visual = markerRoot.GetComponentInChildren<UIPlanetVisuals>(includeInactive: true);
                            if (visual == null)
                            {
                                visual = Object.Instantiate(donorVisual, markerRoot);
                            }
                            visual._spaceObjectId = post.Body;
                            if (visual._activeObjectHint != null)
                            {
                                visual._activeObjectHint._spaceObjectId = post.Body;
                            }
                            visuals.Add(visual);
                        }
                    }
                    ____orbitUsers = users.ToArray();
                    ____planetVisuals = visuals.ToArray();
                }

                foreach (var user in ____orbitUsers)
                {
                    if (user.SpaceObjectId.StartsWith(FringeIdPrefix, StringComparison.Ordinal))
                    {
                        user.gameObject.SetActive(!____travelMetadata.IsInBramfatura);
                    }
                }
            }
        }
    }
}
