using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection.Emit;
using System.Runtime.CompilerServices;
using HarmonyLib;
using MGSC;
using UnityEngine;

namespace ImperiumOfMan
{
    public static partial class Plugin
    {
        private const int OverdriveNeutralStep = 10;
        private const int OverdriveMaxStep = 20;
        private const double OverdriveHeatCapacity = 1000d;
        private const double OverdriveHeatPerHourPerStep = 2d;
        private const double OverdriveCoolingPerHour = 100d;
        private const float OverdriveOrbitExitSeconds = 5f;
        private const string OverdriveStoredHeat = "iom.overdrive.arrival_heat";
        private const string OverdriveReadyAt = "iom.overdrive.ready_at";

        private static readonly ConditionalWeakTable<TravelMetadata, OverdriveFlight> OverdriveFlights = new();

        [ThreadStatic]
        private static OverdriveDeparture _overdriveDeparture;

        private static bool OverdriveTravelHookAvailable { get; set; }
        private static int OverdriveSpeedStep { get; set; } = OverdriveNeutralStep;

        private static void SetOverdriveSpeedStep(int step) =>
            OverdriveSpeedStep = Math.Min(OverdriveMaxStep, Math.Max(OverdriveNeutralStep, step));

        private static double OverdriveAdjustTravelHours(double neutralHours) =>
            OverdriveEnabled ? ScaleOverdriveHours(neutralHours, OverdriveSpeedStep) : neutralHours;

        private static double ScaleOverdriveHours(double neutralHours, int step) =>
            step == OverdriveNeutralStep ? neutralHours : neutralHours / (step / (double)OverdriveNeutralStep);

        private static double CalculateOverdriveHeat(double neutralHours, int step) =>
            Math.Min(OverdriveHeatCapacity, neutralHours * (step - OverdriveNeutralStep) * OverdriveHeatPerHourPerStep);

        private static double OverdriveHeat(TravelMetadata travel, SpaceTime time, StoryTriggers story)
        {
            if (!OverdriveEnabled || travel == null || time == null || story == null)
            {
                return 0d;
            }

            if (travel.IsInTravel && OverdriveFlights.TryGetValue(travel, out var flight))
            {
                if (travel.State != TravelState.Travelling || travel.FlightTime <= OverdriveOrbitExitSeconds)
                {
                    return 0d;
                }

                float elapsed = travel.TravelTimer.Started ? travel.TravelTimer.Time : travel.FlightTimeBeforePause;
                double progress = Mathf.Clamp01((elapsed - OverdriveOrbitExitSeconds) /
                    (travel.FlightTime - OverdriveOrbitExitSeconds));
                return CalculateOverdriveHeat(flight.NeutralHours * progress, flight.Step);
            }

            if (story.FloatMap.TryGetValue(OverdriveStoredHeat, out float arrivalHeat) && arrivalHeat > 0f &&
                story.TimeEventMap.TryGetValue(OverdriveReadyAt, out DateTime readyAt))
            {
                double remainingHeat = (readyAt - time.Time).TotalHours * OverdriveCoolingPerHour;
                return Math.Max(0d, Math.Min(OverdriveHeatCapacity, Math.Min(arrivalHeat, remainingHeat)));
            }

            return 0d;
        }

        private static bool OverdriveIsHeatLocked(TravelMetadata travel, SpaceTime time, StoryTriggers story) =>
            travel != null && !travel.IsInTravel && !travel.IsInBramfatura && OverdriveHeat(travel, time, story) > 0d;

        private static bool OverdriveCanDepart(TravelMetadata travel, SpaceTime time, StoryTriggers story) =>
            travel != null && travel.CanTravel && !travel.IsInTravel && !OverdriveIsHeatLocked(travel, time, story);

        private sealed class OverdriveDeparture(TravelMetadata travel, string target, int step, OverdriveDeparture previous)
        {
            public readonly TravelMetadata Travel = travel;
            public readonly string Target = target;
            public readonly int Step = step;
            public readonly OverdriveDeparture Previous = previous;
            public double NeutralHours;
        }

        private sealed class OverdriveFlight(string target, int step, double neutralHours)
        {
            public readonly string Target = target;
            public readonly int Step = step;
            public readonly double NeutralHours = neutralHours;
        }

        [HarmonyPatch(typeof(StarmapScreen), "DepartureButtonOnClick")]
        private static class OverdriveDepartureAction
        {
            private static bool Prefix(TravelMetadata ____travelMetadata, SpaceTime ____spaceTime,
                StoryTriggers ____storyTriggers, string ____selectedDestinationId, bool ____isTradeShuttleMode,
                out OverdriveDeparture __state)
            {
                __state = null;
                if (!OverdriveEnabled || ____isTradeShuttleMode)
                {
                    return true;
                }

                if (!OverdriveCanDepart(____travelMetadata, ____spaceTime, ____storyTriggers))
                {
                    return false;
                }

                if (OverdriveSpeedStep > OverdriveNeutralStep && !____travelMetadata.IsInBramfatura &&
                    !____travelMetadata.IsMagnumDisabled &&
                    !string.IsNullOrEmpty(____selectedDestinationId) &&
                    !string.Equals(____selectedDestinationId, ____travelMetadata.CurrentSpaceObject, StringComparison.Ordinal))
                {
                    __state = new OverdriveDeparture(____travelMetadata, ____selectedDestinationId,
                        OverdriveSpeedStep, _overdriveDeparture);
                    _overdriveDeparture = __state;
                }

                return true;
            }

            private static void Finalizer(OverdriveDeparture __state, Exception __exception)
            {
                if (__state == null)
                {
                    return;
                }

                _overdriveDeparture = __state.Previous;
                if (__exception == null && __state.NeutralHours > 0d && __state.Travel.IsInTravel &&
                    string.Equals(__state.Travel.TargetSpaceObject, __state.Target, StringComparison.Ordinal))
                {
                    OverdriveFlights.Remove(__state.Travel);
                    OverdriveFlights.Add(__state.Travel, new OverdriveFlight(__state.Target, __state.Step, __state.NeutralHours));
                }
            }
        }

        private static double CaptureOverdriveDepartureHours(double neutralHours, TravelMetadata travel, string destination)
        {
            var departure = _overdriveDeparture;
            if (departure == null || !ReferenceEquals(departure.Travel, travel) ||
                !string.Equals(departure.Target, destination, StringComparison.Ordinal) ||
                !(neutralHours > 0d) || double.IsInfinity(neutralHours))
            {
                return neutralHours;
            }

            departure.NeutralHours = neutralHours;
            return ScaleOverdriveHours(neutralHours, departure.Step);
        }

        [HarmonyPatch(typeof(TravelSystem), nameof(TravelSystem.StartSpaceshipTravel))]
        private static class OverdriveDepartureDuration
        {
            private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
            {
                var code = instructions.ToList();
                var nativeDuration = AccessTools.Method(typeof(TravelSystem), nameof(TravelSystem.GetTravelHoursBetweenPoints));
                var adjustDuration = AccessTools.Method(typeof(Plugin), nameof(CaptureOverdriveDepartureHours));
                int durationCall = code.FindIndex(instruction => instruction.Calls(nativeDuration));
                OverdriveTravelHookAvailable = durationCall >= 0 &&
                    code.FindLastIndex(instruction => instruction.Calls(nativeDuration)) == durationCall;
                if (!OverdriveTravelHookAvailable)
                {
                    Debug.LogWarning("[Cvar_ImperiumOfMan] Overdrive disabled. The native travel duration call could not be identified.");
                    return code;
                }

                // Adjust before the native method advances orbit rings from TravelHoursDuration.
                code.InsertRange(durationCall + 1, new[]
                {
                    new CodeInstruction(OpCodes.Ldarg_S, (byte)4),
                    new CodeInstruction(OpCodes.Ldarg_S, (byte)5),
                    new CodeInstruction(OpCodes.Call, adjustDuration)
                });
                return code;
            }
        }

        [HarmonyPatch(typeof(TravelSystem), nameof(TravelSystem.ProcessSpaceshipTravel))]
        private static class OverdriveArrival
        {
            private static void Postfix(StoryTriggers storyTriggers, SpaceTime spaceTime, TravelMetadata travelData)
            {
                if (travelData.IsInTravel || !OverdriveFlights.TryGetValue(travelData, out var flight))
                {
                    return;
                }

                OverdriveFlights.Remove(travelData);
                if (!OverdriveEnabled || travelData.IsInBramfatura ||
                    !string.Equals(travelData.CurrentSpaceObject, flight.Target, StringComparison.Ordinal))
                {
                    return;
                }

                double heat = CalculateOverdriveHeat(flight.NeutralHours, flight.Step);
                storyTriggers.FloatMap[OverdriveStoredHeat] = (float)heat;
                storyTriggers.TimeEventMap[OverdriveReadyAt] = spaceTime.Time.AddHours(heat / OverdriveCoolingPerHour);
            }
        }

        [HarmonyPatch(typeof(BramEngineDepartment), nameof(BramEngineDepartment.InvokeRequestAction))]
        private static class OverdriveBramfaturaEntry
        {
            private static bool Prefix(TravelMetadata ____travelMetadata, SpaceTime ____spaceTime, ref bool __result)
            {
                if (!OverdriveEnabled || ____travelMetadata.IsInBramfatura)
                {
                    return true;
                }

                var game = SingletonMonoBehaviour<SpaceGameMode>.Instance;
                if (game == null || !OverdriveIsHeatLocked(____travelMetadata, ____spaceTime, game.Get<StoryTriggers>()))
                {
                    return true;
                }

                __result = false;
                return false;
            }
        }
    }
}
