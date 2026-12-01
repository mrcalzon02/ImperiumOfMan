using HarmonyLib;
using MGSC;
using UnityEngine;

namespace ImperiumOfMan
{
    public static partial class Plugin
    {
        private static bool TryCustomOrbitRotation(Spaceship ship, bool aimAtVisual, out Quaternion result)
        {
            result = Quaternion.identity;
            if (!_stationWorldArt || ship == null || ship.IsInTravel || ship.Orbit == null ||
                ship.Orbit.transform.parent == null) return false;
            var body = ship.Orbit.transform.parent.GetComponent<SpaceObject>();
            var mode = SingletonMonoBehaviour<SpaceGameMode>.Instance;
            var travel = mode?.TravelMetadata;
            if (body == null || !IsCustomOrbitalBody(body.ID) || travel == null ||
                travel.IsInTravel || travel.IsInBramfatura || travel.CurrentSpaceObject != body.ID ||
                body.IsDestroyed) return false;
            var target = body.transform.position;
            if (aimAtVisual)
            {
                var renderer = body.GetComponent<StationWorldArtPart>()?.WorldRenderer;
                if (renderer != null && renderer.enabled && renderer.gameObject.activeInHierarchy)
                    target = Vector3.Lerp(target, renderer.bounds.center, .65f);
            }
            // Both positions must be in the same world coordinate system.
            // Do not subtract local positions from different native parents.
            var direction = target - ship.transform.position;
            if (direction.sqrMagnitude < .001f) return false;
            result = Quaternion.LookRotation(direction, Vector3.up);
            return true;
        }

        [HarmonyPatch(typeof(Spaceship), nameof(Spaceship.SetDefaultCameraRotation))]
        private static class CustomOrbitDefaultView
        {
            private static void Postfix(Spaceship __instance, ref Quaternion ____lastValidRotation)
            {
                if (!TryCustomOrbitRotation(__instance, true, out var rotation)) return;
                ____lastValidRotation = rotation;
                __instance.CameraManager.UpdateCameraRotation(rotation, instant: true);
            }
        }

        [HarmonyPatch(typeof(Spaceship), "RotateCamera")]
        private static class CustomOrbitAutoTracking
        {
            private static void Prefix(Spaceship __instance, ref Quaternion rotation,
                ref Quaternion ____lastValidRotation)
            {
                // Native RotateCamera still decides whether to ease or honor
                // manual camera input. Only correct the automatic target.
                if (!TryCustomOrbitRotation(__instance, true, out var target)) return;
                rotation = target;
                ____lastValidRotation = target;
            }
        }

        [HarmonyPatch(typeof(Spaceship), "RotateSpaceship")]
        private static class CustomOrbitShipOrientation
        {
            private static void Prefix(Spaceship __instance, ref Quaternion targetRotation)
            {
                if (TryCustomOrbitRotation(__instance, false, out var target))
                    targetRotation = target * Quaternion.Euler(0, -90, 0);
            }
        }

        [HarmonyPatch(typeof(TravelSystem), nameof(TravelSystem.ProcessSpaceshipTravel))]
        private static class CustomOrbitArrivalView
        {
            private static void Prefix(TravelMetadata travelData, out bool __state) => __state = travelData.IsInTravel;
            private static void Postfix(Spaceship spaceship, TravelMetadata travelData, bool __state)
            {
                if (__state && !travelData.IsInTravel && IsCustomOrbitalBody(travelData.CurrentSpaceObject))
                    spaceship.SetDefaultCameraRotation();
            }
        }
    }
}
