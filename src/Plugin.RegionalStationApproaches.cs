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
        // Orbital approach identity is separate from the facility's station ID,
        // owner, inventory, mission template and actual planetary geography.
        // Existing saves migrate only the known old SpaceObjectId values.
        private sealed class RegionalApproach(string station, string previous, string body,
            string parent, string label, string model, int lane)
        {
            internal readonly string Station = station, Previous = previous, Body = body,
                Parent = parent, Label = label, Model = model;
            internal readonly int Lane = lane;
        }

        private static readonly RegionalApproach[] RegionalApproaches =
        [
            new(FoundryStation, "mars", "iomFoundryPrimarisOrbit", "mars", "Foundry Primaris", "iom_station_primaris_foundry_pattern", 0),
            new(CinderBasinMine, "mars", "iomCinderBasinMineOrbit", "mars", "Cinder Basin Mine", "iom_station_asteroid_imperial_mine", 1),
            new(HesperiaFabrication, "mars", "iomHesperiaFabricationOrbit", "mars", "Hesperia Fabrication", "iom_station_primaris_foundry_pattern", 2),
            new(VallisGrowworks, "mars", "iomVallisGrowworksOrbit", "mars", "Vallis Growworks", "iom_station_asteroid_imperial_habitat", 3),
            new(PhobosStation, "phobos", "iomPhobosOrbit", "mars", "Phobos Station", "iom_station_phalanx_pattern", 4),
            new("iomHollowSignalDepot", "phobos", "iomHollowSignalDepotOrbit", "mars", "Hollow Signal Depot", "iom_station_asteroid_imperial_relay", 5),
            new(HavocStation, "havoc", "iomHavocOrbit", "venus", "Havoc Station", "iom_station_primaris_foundry_pattern", 0),
            new("iomVeiledGate", "venus", "iomVeiledGateOrbit", "venus", "Veiled Gate", "iom_station_asteroid_chaos_shrine", 1),
            new(NeithVault, NeithBody, NeithBody, "venus", "Neith", "iom_station_asteroid_imperial_habitat", 2),
            new(BroadswordStation, "titan", "iomBroadswordOrbit", "titan", "Broadsword Station", "iom_station_phalanx_pattern", 0),
            new(BlackMeridian, "titan", "iomBlackMeridianOrbit", "titan", "Black Meridian", "iom_station_black_meridian_pattern", 1)
        ];
        private static readonly Dictionary<string, RegionalApproach> ApproachByStation =
            RegionalApproaches.ToDictionary(a => a.Station, StringComparer.Ordinal);
        private static readonly Dictionary<string, RegionalApproach> ApproachByBody =
            RegionalApproaches.ToDictionary(a => a.Body, StringComparer.Ordinal);

        private static bool TryGetRegionalStationModel(string body, out string model)
        {
            if (ApproachByBody.TryGetValue(body, out var site))
            { model = site.Model; return true; }
            model = null;
            return false;
        }

        private static bool IsCustomOrbitalBody(string id) =>
            id != null && (FringeWorldModels.ContainsKey(id) || ApproachByBody.ContainsKey(id));

        private static void ConfigureRegionalStationApproach(string station, ref string body,
            ref SpaceObjectRecord record)
        {
            if (!ApproachByStation.TryGetValue(station, out var site)) return;
            if (body != site.Previous || (record != null && record.Id != site.Body))
                throw new InvalidOperationException("Unexpected regional station identity " + station + ": " + body);
            // Native station-neighbour logic resolves only one parent level.
            // Keep the Titan facilities in Saturn's native logical region
            // while their physical motion rails remain centred on Titan.
            string logicalParent = site.Parent == "titan" ? "saturn" : site.Parent;
            var parent = Data.SpaceObjects.GetRecord(logicalParent);
            var donor = Data.SpaceObjects.GetRecord("havoc");
            if (parent == null || donor == null) throw new InvalidOperationException("Missing regional approach donor " + site.Parent);
            body = site.Body;
            bool newIdentity = record == null;
            record ??= new SpaceObjectRecord
            {
                Id = site.Body,
                Available = true,
                ContentDescriptor = donor.ContentDescriptor,
                SpaceObjectType = SpaceObjectType.Satelite,
                ParentId = logicalParent
            };
            record.RootNeighbourIndex = parent.RootNeighbourIndex;
            if (newIdentity)
            {
                var portrait = Data.Portraits.GetRecord("spaceobject_havoc");
                StageRecord(Data.Portraits, "spaceobject_" + site.Body, new ConfigTableRecord
                {
                    Id = "spaceobject_" + site.Body,
                    ContentDescriptor = portrait.ContentDescriptor
                });
                Registrations.Add(() => TranslationPatch.AddRegionalApproachBody(site.Body, site.Label,
                    site.Parent == "mars" ? "Mars" : site.Parent == "venus" ? "Venus" : "Titan"));
            }
        }

        private static bool MigrateRegionalStations(State state)
        {
            var stations = state.Get<Stations>();
            if (stations == null) return false;
            bool changed = false;
            foreach (var station in stations.Values)
            {
                if (!ApproachByStation.TryGetValue(station.Id, out var site) ||
                    station.SpaceObjectId != site.Previous || site.Previous == site.Body ||
                    Data.SpaceObjects.GetRecord(site.Body) == null) continue;
                station.SpaceObjectId = site.Body;
                changed = true;
                Debug.Log("[IOM regional orbit] Migrated " + station.Id + " / " + site.Previous + " -> " + site.Body);
            }
            if (changed)
            {
                var cache = state.Get<FactionCachedData>();
                if (cache != null) CacheSystem.CacheStationNeighbours(cache, stations);
            }
            return changed;
        }

        [Hook(ModHookType.AfterSpaceLoaded)]
        public static void RestoreRegionalStationApproaches(IModContext context) =>
            MigrateRegionalStations(context.State);

        [Hook(ModHookType.SpaceStarted)]
        public static void RefreshRegionalStationApproaches(IModContext context)
        {
            // Also covers a station created by another AfterSpaceLoaded hook.
            // A save already at an old native planet stays there; no teleport.
            if (MigrateRegionalStations(context.State))
            {
                var travel = context.State.Get<TravelMetadata>();
                if (travel != null && !travel.IsInTravel)
                    UI.Get<SpaceHudScreen>()?.RefreshUIOnArrival(travel.CurrentSpaceObject);
            }
        }

        [HarmonyPatch(typeof(SpaceObjects), nameof(SpaceObjects.FillWithContent))]
        private static class RegionalStationScene
        {
            private static void Prefix(ref SpaceObject[] spaceObjects)
            {
                var container = SingletonMonoBehaviour<SpacemapContainer>.Instance;
                var donor = spaceObjects.FirstOrDefault(b => b.ID == "vesta");
                var reference = spaceObjects.FirstOrDefault(b => b.ID == "mars");
                if (container == null || donor == null || reference == null) return;
                var bodies = spaceObjects.ToList();
                var rings = container.OrbitRings.ToList();
                foreach (var region in RegionalApproaches.GroupBy(a => a.Parent))
                {
                    var parent = bodies.FirstOrDefault(b => b.ID == region.Key);
                    if (parent == null) throw new InvalidOperationException("Missing approach parent " + region.Key);
                    var group = container.GetObjectGroup(parent);
                    if (group == null) throw new InvalidOperationException("Missing native regional object group " + region.Key);
                    var parentRail = rings.FirstOrDefault(r => r._orbitalUsers != null && r._orbitalUsers.Contains(parent));
                    float localRadius = reference.OrbitRing.GetMaxOrbitRadius() * .65f;
                    float nativeExtent = Mathf.Max(parent.OrbitRing.GetMaxOrbitRadius(), BodyMeshSpanAtFullScale(parent) * .5f);
                    // Use actual native motion rings, NOT the satellite's
                    // own small ship orbit. Keep new lanes clear of every
                    // native member's local orbital envelope.
                    foreach (var rail in rings.Where(r => r._orbitalUsers != null && r.transform.parent == parent.transform))
                    {
                        foreach (var other in rail._orbitalUsers.OfType<SpaceObject>())
                        {
                            if (other == parent || ApproachByBody.ContainsKey(other.ID)) continue;
                            nativeExtent = Mathf.Max(nativeExtent, rail.GetMaxOrbitRadius() +
                                Mathf.Max(other.OrbitRing.GetMaxOrbitRadius(), BodyMeshSpanAtFullScale(other) * .5f));
                        }
                    }
                    foreach (var site in region.OrderBy(a => a.Lane))
                    {
                        if (Data.SpaceObjects.GetRecord(site.Body) == null || bodies.Any(b => b.ID == site.Body)) continue;
                        // One independent radial lane per approach. Adjacent
                        // lanes have more clearance than two ship orbit radii.
                        // Native pathfinding still sees the existing planet/
                        // satellite group and can avoid its other bodies.
                        float radius = nativeExtent + localRadius * 2f + 18f +
                            site.Lane * (localRadius * 2f + 18f);
                        var rail = Object.Instantiate(parent.OrbitRing, parent.transform, false);
                        rail.name = site.Label + " regional rail";
                        rail.transform.localPosition = Vector3.zero;
                        rail.transform.localRotation = Quaternion.identity;
                        rail.transform.localScale = Vector3.one;
                        rail._orbitalUsers = [];
                        rail._priority = parentRail != null && parentRail.Priority > int.MinValue + 64
                            ? parentRail.Priority - 1 : int.MinValue + 64;
                        var ellipse = rail.EllipseGenerator;
                        // Preserve the parent region's native orbital plane.
                        var nativeEllipse = parent.OrbitRing.EllipseGenerator;
                        float ratio = radius / Mathf.Max(.001f, parent.OrbitRing.GetMaxOrbitRadius());
                        ellipse.SetScales(nativeEllipse.XYScale * ratio, nativeEllipse.ZScale * ratio);
                        ellipse.CalculateEllipse();

                        var body = Object.Instantiate(donor, container.WorldRoot, false);
                        body.name = site.Label;
                        body._id = site.Body;
                        body.Available = true; body.IsDestroyed = false; body.IsDamaged = false;
                        body._relativeSpeedTarget = null;
                        body._normalizedOrbitSpeed = Math.Max(1e-10, Math.Abs(donor.NormalizedSpeedPerSec) /
                            Math.Pow(Math.Max(1f, radius / Mathf.Max(1f, localRadius)), 1.5));
                        body.Progress = (.17 + site.Lane * .173) % 1.0;
                        body._inactiveSizeScale *= .75f;
                        rail.AddOrbitUser(body);
                        rings.Add(rail);
                        rings.Add(CreateFringeCloseOrbit(body, reference));
                        group.SpaceObjects.Add(body);
                        // Keep the scene body array contiguous by region.
                        int last = bodies.FindLastIndex(b => b.ID == site.Parent ||
                            Data.SpaceObjects.GetRecord(b.ID)?.ParentId == site.Parent ||
                            (ApproachByBody.TryGetValue(b.ID, out var preceding) && preceding.Parent == site.Parent));
                        bodies.Insert(last + 1, body);
                        Debug.Log("[IOM regional orbit] " + site.Station + " / body " + site.Body +
                            " / parent " + site.Parent + " / rail radius " + radius +
                            " / native envelope " + nativeExtent + " / local radius " + body.OrbitRing.GetMaxOrbitRadius());
                    }
                }
                container._orbitRings = rings.OrderByDescending(r => r.Priority).ToArray();
                container._spaceObjects = bodies.ToArray();
                spaceObjects = container.SpaceObjects;
            }
        }

        [HarmonyPatch(typeof(StarmapScreen), "OnEnable")]
        private static class RegionalStationMarkers
        {
            private static void Prefix(ref UiOrbitUser[] ____orbitUsers, ref UIPlanetVisuals[] ____planetVisuals,
                TravelMetadata ____travelMetadata)
            {
                var users = ____orbitUsers.ToList();
                var visuals = ____planetVisuals.ToList();
                foreach (var site in RegionalApproaches)
                {
                    if (Data.SpaceObjects.GetRecord(site.Body) == null) continue;
                    var existing = users.FirstOrDefault(u => u.SpaceObjectId == site.Body);
                    if (existing != null)
                    { existing.gameObject.SetActive(!____travelMetadata.IsInBramfatura); continue; }
                    var parent = users.FirstOrDefault(u => u.SpaceObjectId == site.Parent);
                    string donorId = site.Parent == "mars" ? "phobos" : site.Parent == "venus" ? "havoc" : "hyperion";
                    var donor = users.FirstOrDefault(u => u.SpaceObjectId == donorId);
                    var donorVisual = visuals.FirstOrDefault(v => v.SpaceObjectId == donorId);
                    if (parent == null || donor == null || donorVisual == null)
                    { Debug.LogWarning("[IOM regional orbit] Missing map donor for " + site.Body); continue; }
                    var native = donor._ellipseGenerator;
                    var ellipse = new GameObject(site.Label + " map approach", typeof(RectTransform))
                        .AddComponent<UIEllipseGenerator>();
                    // The marker ellipse follows its actual regional parent.
                    ellipse.transform.SetParent(parent.UserTransform, false);
                    var rt = (RectTransform)ellipse.transform;
                    rt.anchorMin = rt.anchorMax = new Vector2(.5f, .5f);
                    rt.pivot = new Vector2(.5f, .5f);
                    rt.anchoredPosition = Vector2.zero;
                    float baseRadius = Mathf.Max(24f, Mathf.Max(native.XScale, native.YScale));
                    float radius = baseRadius * (1.12f + site.Lane * .17f);
                    if (site.Parent == "titan") radius = Mathf.Max(24f, radius * .38f);
                    ellipse.XScale = radius;
                    ellipse.YScale = radius * .72f;
                    ellipse.EllipseSegments = native.EllipseSegments;
                    ellipse.CalculateEllipse();
                    // UIEllipseGenerator.Evaluate returns a local offset,
                    // not the generator's world position. Parent the marker
                    // to the regional marker so the offset really follows it.
                    var root = Object.Instantiate(donor.UserTransform, parent.UserTransform, false);
                    root.name = site.Label + " approach marker";
                    root.anchorMin = root.anchorMax = new Vector2(.5f, .5f);
                    root.pivot = new Vector2(.5f, .5f);
                    root.anchoredPosition = Vector2.zero;
                    root.localScale *= .78f;
                    var user = root.GetComponent<UiOrbitUser>() ?? root.gameObject.AddComponent<UiOrbitUser>();
                    user._userTransform = root;
                    user._spaceObjectId = site.Body;
                    user._ellipseGenerator = ellipse;
                    users.Add(user);
                    var visual = root.GetComponentInChildren<UIPlanetVisuals>(true);
                    if (visual == null) visual = Object.Instantiate(donorVisual, root);
                    visual._spaceObjectId = site.Body;
                    if (visual._activeObjectHint != null) visual._activeObjectHint._spaceObjectId = site.Body;
                    visuals.Add(visual);
                    user.gameObject.SetActive(!____travelMetadata.IsInBramfatura);
                }
                ____orbitUsers = users.ToArray();
                ____planetVisuals = visuals.ToArray();
            }
        }

        [HarmonyPatch(typeof(StarmapScreen), "SpawnSpaceObjectPanels")]
        private static class RegionalStationPanelOrder
        {
            private static void Postfix(List<StarmapSpaceObjectPanel> ____panels)
            {
                // Native panels are created in config-record order. New records
                // append to the config table; insert them after their real parent
                // rather than displaying Venus locations under Saturn.
                var ordered = ____panels.Where(p => !ApproachByBody.ContainsKey(p.SpaceObjectId)).ToList();
                foreach (var site in RegionalApproaches)
                {
                    var panel = ____panels.FirstOrDefault(p => p.SpaceObjectId == site.Body);
                    if (panel == null) continue;
                    int last = ordered.FindLastIndex(p => p.SpaceObjectId == site.Parent ||
                        Data.SpaceObjects.GetRecord(p.SpaceObjectId)?.ParentId == site.Parent ||
                        (ApproachByBody.TryGetValue(p.SpaceObjectId, out var preceding) && preceding.Parent == site.Parent));
                    if (last < 0) ordered.Add(panel);
                    else ordered.Insert(last + 1, panel);
                }
                for (int i = 0; i < ordered.Count; i++) ordered[i].transform.SetSiblingIndex(i);
                ____panels.Clear();
                ____panels.AddRange(ordered);
            }
        }
    }
}
