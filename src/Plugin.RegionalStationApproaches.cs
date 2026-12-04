using System;
using System.Collections.Generic;
using HarmonyLib;
using MGSC;
using UnityEngine;

namespace ImperiumOfMan
{
    public static partial class Plugin
    {
        private static readonly Dictionary<string, string> RetiredRegionalBodies = new(StringComparer.Ordinal)
        {
            ["iomFoundryPrimarisOrbit"] = "mars",
            ["iomCinderBasinMineOrbit"] = "mars",
            ["iomHesperiaFabricationOrbit"] = "mars",
            ["iomVallisGrowworksOrbit"] = "mars",
            ["iomPhobosOrbit"] = "phobos",
            ["iomHollowSignalDepotOrbit"] = "phobos",
            ["iomHavocOrbit"] = "havoc",
            ["iomNeith"] = "havoc",
            ["iomVeiledGateOrbit"] = "venus",
            ["iomBroadswordOrbit"] = "titan",
            ["iomBlackMeridianOrbit"] = "titan"
        };

        private static string RemapRetiredApproach(string body)
        {
            if (string.IsNullOrEmpty(body)) return body;
            if (RetiredRegionalBodies.TryGetValue(body, out var regional)) return regional;
            return FringeRetiredBodies.TryGetValue(body, out var fringe) ? fringe : body;
        }

        private static bool IsCustomOrbitalBody(string id) => id != null && FringeWorldModels.ContainsKey(id);

        // Saved station instances own their body IDs. Update these before the native
        // neighbour cache looks up retired config records, including on save load.
        [HarmonyPatch(typeof(CacheSystem), nameof(CacheSystem.CacheStationNeighbours))]
        private static class MigratedStationNeighbours
        {
            private static void Prefix(Stations stations) => MigrateStationLocations(stations);
        }

        private static bool MigrateStationLocations(Stations stations)
        {
            if (stations == null) return false;
            bool changed = false;
            foreach (var station in stations.Values)
            {
                string destination = RemapRetiredApproach(station.SpaceObjectId);
                if (destination == station.SpaceObjectId || Data.SpaceObjects.GetRecord(destination) == null) continue;
                Debug.Log("[IOM station locations] " + station.Id + " / " + station.SpaceObjectId + " -> " + destination);
                station.SpaceObjectId = destination;
                changed = true;
            }
            return changed;
        }

        private static void MigrateShipOrbit(TravelMetadata travel)
        {
            if (travel == null) return;
            string current = RemapRetiredApproach(travel.CurrentSpaceObject);
            if (current == travel.CurrentSpaceObject) return;
            Debug.Log("[IOM station locations] Restored ship orbit " + travel.CurrentSpaceObject + " -> " + current);
            travel.CurrentSpaceObject = current;
        }

        [Hook(ModHookType.AfterSaveLoaded)]
        public static void RestoreSavedStationLocations(IModContext context)
        {
            var state = context.State;
            MigrateShipOrbit(state.Get<TravelMetadata>());
            MigrateStationLocations(state.Get<Stations>());
        }

        // Dungeon return also reaches the native orbit setup. Resolve a retired
        // ID before MoveSpaceshipOnOrbit performs its first body lookup.
        [HarmonyPatch(typeof(TravelSystem), nameof(TravelSystem.MoveSpaceshipOnOrbit))]
        private static class MigratedShipOrbit
        {
            private static void Prefix(TravelMetadata travelData, Stations stations, ref string objectId)
            {
                objectId = RemapRetiredApproach(objectId);
                MigrateShipOrbit(travelData);
                MigrateStationLocations(stations);
            }
        }

        [Hook(ModHookType.AfterSpaceLoaded)]
        public static void RestoreStationLocations(IModContext context)
        {
            var state = context.State;
            var stations = state.Get<Stations>();
            var cache = state.Get<FactionCachedData>();
            if (MigrateStationLocations(stations) && cache != null)
                CacheSystem.CacheStationNeighbours(cache, stations);
        }
    }
}
