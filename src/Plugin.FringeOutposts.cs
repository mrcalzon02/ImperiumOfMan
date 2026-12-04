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
        private const int OutpostsPerDestination = 4;
        private const string FringeBodyDonor = "vesta";
        private const float FringeOrbitalClearance = 18f;
        private static double _fringePhaseSpacing;

        private static double FringePhase(double saturnProgress, int lane)
        {
            double phase = saturnProgress + (lane - (FringeDestinations.Length - 1) * .5d) * _fringePhaseSpacing;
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
            // Include the native Saturn moons and their local orbital envelopes.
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

        // Each group of four shares its first outpost's existing body, from the
        // first crossing beyond Saturn to the outermost belt.
        private static readonly FringeOutpost[] FringeOutposts =
        [
            new("Ashmouth", "Ashmouth", "Ashmouth Anchorage", "ASH", "CattaramFeral", "Spaceport",
                "The anchorage on an ash-dark rock at the first crossing beyond Saturn."),
            new("Wakescar", "Wakescar", "Wakescar Listening Post", "WAK", "RonFeral", "Router",
                "A listening post buried in Ashmouth's old collision scar. Its receivers track passing drives."),
            new("Blackglass", "Blackglass", "Blackglass Relay", "BLG", "UnchainedBelt", "Router",
                "An unattended tracking mast on Ashmouth turned into a paid listening post by Belt salvagers."),
            new("CopperJaw", "Copper Jaw", "Copper Jaw Breakers", "CPJ", "ScrivnusFeral", "Industrial",
                "A breaker yard hangs between two copper-colored ridges on Ashmouth."),
            new("SlagVigil", "Slag Vigil", "Slag Vigil Foundry", "SLV", "FlaurosFeral", "Industrial",
                "The small foundry below the docking spindle supplies the reclaimers with frame stock."),
            new("SaltCairn", "Salt Cairn", "Salt Cairn Archive", "SCA", "RonFeral", "Lab",
                "A sealed archive drilled through a bank of salt and black ice at Slag Vigil."),
            new("SumpChoir", "Sump Choir", "Sump Choir Cages", "SUM", "DuggurFeral", "Station",
                "Duggur's cage deck occupies Slag Vigil's former coolant station."),
            new("StoneDebt", "Stone Debt", "Stone Debt Bonded Hold", "SDB", "CattaramFeral", "Spaceport",
                "A bonded hold at Slag Vigil where a crane lifts sealed levies into passing barges."),
            new("BleachedMast", "Bleached Mast", "Bleached Mast Choir", "BMC", "OlirnaFeral", "Router",
                "A long-range transmitter protrudes from the face of this white rock."),
            new("BloodToll", "Blood Toll", "Blood Toll Gate", "BTG", "GannixFeral", "Military",
                "Bleached Mast's gun deck commands the gap between two slow fields of debris."),
            new("Kedge", "Kedge", "Kedge Recovery Post", "KRP", "CoreWard", "Spaceport",
                "CoreWard keeps a condemned hull moored alongside its salvage office at Bleached Mast."),
            new("CinderLock", "Cinder Lock", "Cinder Lock Furnace", "CLF", "UrFeral", "Industrial",
                "Heat leaks through Bleached Mast's rock around the furnace and its assembly bay."),
            new("BlueRuin", "Blue Ruin", "Blue Ruin Observatory", "BRO", "ShartamakhumFeral", "Lab",
                "The little observatory uses mirrors embedded in blue ice to read the outer crossings."),
            new("SableMile", "Sable Mile", "Sable Mile Redoubt", "SMR", "ScrivnusFeral", "Military",
                "A meeting chamber sits behind Blue Ruin's defended docking collar."),
            new("HoundsRest", "Hound's Rest", "Hound's Rest Kennels", "HRK", "OlirnaFeral", "Station",
                "A former waystation on Blue Ruin houses pens for the hounds that guard the gate."),
            new("EbonCrown", "Ebon Crown", "Ebon Crown Gate", "ECG", "OlirnaFeral", "Military",
                "A gate station at Blue Ruin's last charted berth. Its collar can shut the outer crossing.")
        ];

        private static readonly FringeOutpost[] FringeDestinations = FringeOutposts
            .Where((_, index) => index % OutpostsPerDestination == 0).ToArray();

        private static readonly float[] FringeOrbitScales = new float[FringeDestinations.Length];

        private static FringeOutpost FringeDestination(int outpostIndex) =>
            FringeDestinations[outpostIndex / OutpostsPerDestination];

        private static readonly Dictionary<string, string> FringeRetiredBodies = FringeOutposts
            .Select((outpost, index) => (Body: outpost.Body, Destination: FringeDestination(index).Body))
            .Where(entry => entry.Body != entry.Destination)
            .ToDictionary(entry => entry.Body, entry => entry.Destination, StringComparer.Ordinal);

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

            SpaceObjectRecord body = null;
            for (int index = 0; index < FringeOutposts.Length; index++)
            {
                FringeOutpost post = FringeOutposts[index];
                FringeOutpost destination = FringeDestination(index);
                if (destination == post)
                {
                    body = new SpaceObjectRecord
                    {
                        Id = destination.Body,
                        Available = true,
                        SpaceObjectType = SpaceObjectType.Planet,
                        RootNeighbourIndex = saturnNeighbour + 1 + index / OutpostsPerDestination,
                        ContentDescriptor = Data.SpaceObjects.GetRecord(FringeBodyDonor).ContentDescriptor
                    };
                    StageRecord(Data.SpaceObjects, body.Id, body);
                    string portraitId = "spaceobject_" + destination.Body;
                    StageRecord(Data.Portraits, portraitId, new ConfigTableRecord
                    {
                        Id = portraitId,
                        ContentDescriptor = Data.Portraits.GetRecord("spaceobject_" + FringeBodyDonor).ContentDescriptor
                    });
                    Registrations.Add(() => TranslationPatch.AddFringeBody(destination.Body, destination.Rock,
                        "Four outposts share this asteroid in the Saturn fringe."));
                }
                string type = post.Template switch
                {
                    "orbit_Military" => "Military",
                    "orbit_Industrial" => "Industrial",
                    "orbit_Lab" => "Lab",
                    _ => "SpaceStation"
                };
                string bramfatura = FringeHosts.TryGetValue(post.Faction, out var host) ? host.Bramfatura : "No_Bramfatura";
                RegisterStation(stationDonor, type == "Industrial" ? forge : depot, post.Id, destination.Body, type,
                    receipt: null, powerGain: 0, techLevelGain: 0, uncapturable: true, missionTemplateId: post.Template,
                    bramfaturaId: bramfatura, initialPopulation: 1200, maxPopulation: 3600, captureChance: 0f,
                    customBody: body, corpReceipts: ["growth_basic"], initialOwner: post.Faction);
                Registrations.Add(() =>
                {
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
            [HarmonyPriority(Priority.Last)]
            private static void Prefix(ref SpaceObject[] spaceObjects)
            {
                if (Data.SpaceObjects.GetRecord(FringeDestinations[0].Body) == null ||
                    spaceObjects.Any(body => body.ID == FringeDestinations[0].Body))
                {
                    return;
                }

                var container = SingletonMonoBehaviour<SpacemapContainer>.Instance;
                var donor = spaceObjects.First(body => body.ID == FringeBodyDonor);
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
                _fringePhaseSpacing = pitch / sourceRing.OrbitLengthInMeters;
                for (int orbit = 0; orbit < FringeDestinations.Length; orbit++)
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

                    var destination = FringeDestinations[orbit];
                    var body = Object.Instantiate(donor, container.WorldRoot, false);
                    body.name = destination.Rock;
                    body._id = destination.Body;
                    body._relativeSpeedTarget = saturn;
                    body._relativeSpeedCoef = 1d;
                    body._normalizedOrbitSpeed = saturn.NormalizedSpeedPerSec;
                    body.Progress = FringePhase(saturn.Progress, orbit);
                    body._fullSizeScale *= 0.75f;
                    body._inactiveSizeScale *= 0.75f;
                    ring.AddOrbitUser(body);
                    rings.Add(CreateFringeCloseOrbit(body, closeOrbitReference));
                    bodies.Add(body);

                    var group = new GameObject(destination.Rock + " group").AddComponent<SpaceObjectGroup>();
                    group.transform.SetParent(container.WorldRoot, worldPositionStays: false);
                    group._spaceObjects = [body];
                    group._scaleMode = SpaceObjectGroup.ScaleMode.All;
                    groups.Add(group);
                }
                container._spaceObjectGroups = groups.ToArray();
                container._orbitRings = rings.OrderByDescending(ring => ring.Priority).ToArray();
                container._spaceObjects = bodies.ToArray();
                spaceObjects = container.SpaceObjects;
            }

            private static void Postfix(SpaceObject[] spaceObjects)
            {
                // Keep the four saved hub bodies in Saturn's co-moving sector.
                var saturn = spaceObjects.FirstOrDefault(b => b.ID == "saturn");
                if (saturn == null || _fringePhaseSpacing <= 0d) return;
                for (int lane = 0; lane < FringeDestinations.Length; lane++)
                {
                    var destination = FringeDestinations[lane];
                    var body = spaceObjects.FirstOrDefault(b => b.ID == destination.Body);
                    if (body != null) body.Progress = FringePhase(saturn.Progress, lane);
                }
            }
        }

        [HarmonyPatch(typeof(StarmapScreen), "OnEnable")]
        private static class FringeStarmapMarkers
        {
            private static void Prefix(ref UiOrbitUser[] ____orbitUsers, ref UIPlanetVisuals[] ____planetVisuals,
                TravelMetadata ____travelMetadata)
            {
                if (Data.SpaceObjects.GetRecord(FringeDestinations[0].Body) == null)
                {
                    return;
                }

                if (!____orbitUsers.Any(user => user.SpaceObjectId == FringeDestinations[0].Body))
                {
                    var saturnMarker = ____orbitUsers.First(user => user.SpaceObjectId == "saturn");
                    var nativeOrbit = saturnMarker._ellipseGenerator;
                    if (FringeOrbitScales.Any(scale => scale <= 1f)) return;
                    var donor = ____orbitUsers.First(user => user.SpaceObjectId == FringeBodyDonor);
                    var donorVisual = ____planetVisuals.First(visual => visual.SpaceObjectId == FringeBodyDonor);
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

                        var destination = FringeDestinations[orbit];
                        var markerRoot = Object.Instantiate(donor.UserTransform, saturnMarker.UserTransform.parent, false);
                        markerRoot.anchorMin = saturnMarker.UserTransform.anchorMin;
                        markerRoot.anchorMax = saturnMarker.UserTransform.anchorMax;
                        markerRoot.name = destination.Rock + " marker";
                        markerRoot.localScale *= 0.75f;
                        var marker = markerRoot.GetComponent<UiOrbitUser>() ?? markerRoot.gameObject.AddComponent<UiOrbitUser>();
                        marker._userTransform = markerRoot;
                        marker._spaceObjectId = destination.Body;
                        marker._ellipseGenerator = ellipse;
                        users.Add(marker);

                        var visual = markerRoot.GetComponentInChildren<UIPlanetVisuals>(includeInactive: true);
                        if (visual == null)
                        {
                            visual = Object.Instantiate(donorVisual, markerRoot);
                        }
                        visual._spaceObjectId = destination.Body;
                        if (visual._activeObjectHint != null)
                        {
                            visual._activeObjectHint._spaceObjectId = destination.Body;
                        }
                        visuals.Add(visual);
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
