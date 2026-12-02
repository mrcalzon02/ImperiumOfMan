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
        private static readonly Dictionary<ActorDescriptor, (string Weapon, Vector3 Muzzle)> MachineVisuals = new();
        private static readonly Dictionary<string, string> MachineActorsByRole = new();

        private static string RegisterDeployableWorldModel(string id, string donorId, string weapon)
        {
            string actorId = id + "_world";
            var donor = (ActorDescriptor)Data.Actors.GetRecord(donorId).ContentDescriptor;
            var actor = Object.Instantiate(donor);
            actor.name = actorId;
            // Keep the registered actor ID even when the installed game uses
            // a different animation format. The donor remains renderable.
            if (_nativeMachineEmitterReady && LegacyActorFrames.TryRead(donor, out var native))
            {
                try
                {
                    ApplyLegacyMachineWorldModel(id, actorId, actor, donor, weapon, native);
                }
                catch (Exception error)
                {
                    // This is visual-only work, before either descriptor is
                    // registered. Discard the incomplete clone; the untouched
                    // native donor is the safe fallback, never a missing actor.
                    Object.Destroy(actor);
                    actor = Object.Instantiate(donor);
                    actor.name = actorId;
                    Debug.LogWarning("[Cvar_ImperiumOfMan] Custom machine visuals unavailable for " +
                        actorId + ": " + error.GetType().Name + " " + error.Message);
                }
            }
            if (!MachineVisuals.ContainsKey(actor))
                Debug.LogWarning("[Cvar_ImperiumOfMan] Native donor model retained for " + actorId);
            StageRecord(Data.Actors, actorId, new ActorRecord { Id = actorId, ContentDescriptor = actor, Gender = Gender.None });
            StageDescriptor("actors", actorId, actor);
            MachineActorsByRole.Add(id + "_ally", actorId);
            return actorId;
        }

        private static void ApplyLegacyMachineWorldModel(string id, string actorId, ActorDescriptor actor,
            ActorDescriptor donor, string weapon, LegacyActorFrames native)
        {
            var (points, uv, triangles) = ReadEmbeddedMesh(actorId);
            var animations = native.Animations;
            var idle = native.MeshAt(animations[AnimationType.Idle], 0);
            Bounds authored = new(points[0], Vector3.zero);
            foreach (var point in points)
            {
                authored.Encapsulate(point);
            }

            // The rotor span and loading forks should never determine the height of the hull.
            var rest = idle.bounds;
            float scale = id switch
            {
                SurveyDrone => 0.24f / authored.size.x,
                MuleDrone => 0.18f / authored.size.y,
                _ => Mathf.Clamp(rest.size.y, 0.22f, 0.38f) / authored.size.y
            };
            Vector3 origin = new(rest.center.x, rest.min.y, rest.center.z);
            Vector3 authoredOrigin = new(0f, authored.min.y, 0f);
            Vector3 Fit(Vector3 point) => origin + (point - authoredOrigin) * scale;
            var fitted = points.Select(Fit).ToArray();

            var muzzle = id switch
            {
                ArcSentry => new Vector3(0f, 0.61f, 0.225f),
                LanceSentry => new Vector3(0f, 0.88f, 1.013f),
                SurveyDrone => new Vector3(0.19f, 0.44f, 0.417f),
                BorehandDroid => new Vector3(0.49f, 0.61f, 0.62f),
                ConciergeDroid => new Vector3(0.34f, 0.538f, 0.356f),
                _ => new Vector3(0f, 0.12f, 1.0f)
            };

            var texture = ReadItemSprite(actorId + "_model", null).texture;
            var generated = BuildMachineAnimations(actorId, id, native, animations, idle, fitted, uv, triangles);
            native.Assign(actor, generated, native.Skin.Select(_ => (Texture)texture).ToList());
            actor._activityStatusY = Mathf.Max(donor.ActivityStatusY, origin.y + authored.size.y * scale + 0.03f);
            MachineVisuals.Add(actor, (weapon, Fit(muzzle)));
        }

        private static object BuildMachineAnimations(string actorId, string id, LegacyActorFrames native,
            Dictionary<AnimationType, Array> animations, Mesh idle,
            Vector3[] points, Vector2[] uv, int[] triangles)
        {
            var packed = native.CreatePacked(out var custom);
            var atRest = MachineMesh(actorId + "_rest", points, uv, triangles);
            var idleVertices = idle.vertices;
            int hullAnchor = NearestPoseVertex(idleVertices, idle.bounds.center);
            foreach (var pair in animations)
            {
                var frames = native.NewFrames(pair.Value);
                custom.Add(pair.Key, frames);
                for (int i = 0; i < frames.Length; i++)
                {
                    var original = pair.Value.GetValue(i);
                    Mesh mesh = atRest;
                    if (id == SurveyDrone || pair.Key == AnimationType.Death || pair.Key == AnimationType.Walk &&
                        (id == BorehandDroid || id == ConciergeDroid))
                    {
                        var nativePose = id == SurveyDrone ? native.MeshAt(pair.Value, i).vertices : idleVertices;
                        float bob = hullAnchor < nativePose.Length
                            ? Mathf.Clamp(nativePose[hullAnchor].y - idleVertices[hullAnchor].y, -0.04f, 0.04f)
                            : 0f;
                        float phase = (float)i / Math.Max(1, frames.Length - 1);
                        var moved = new Vector3[points.Length];
                        Quaternion fall = Quaternion.Euler(pair.Key == AnimationType.Death ? 70f * phase : 0f, 0f, 0f);
                        for (int vertex = 0; vertex < points.Length; vertex++)
                        {
                            Vector3 point = points[vertex];
                            if (pair.Key == AnimationType.Death)
                            {
                                point = idle.bounds.center + fall * (point - idle.bounds.center);
                            }
                            else if (id == SurveyDrone)
                            {
                                point.y += bob;
                            }
                            else
                            {
                                float lowerBody = 1f - Mathf.SmoothStep(0f, 1f,
                                    Mathf.InverseLerp(idle.bounds.min.y, idle.bounds.center.y, point.y));
                                float step = Mathf.Sin(phase * Mathf.PI * 2f) * Mathf.Sign(point.x - idle.bounds.center.x);
                                point.z += step * lowerBody * 0.032f;
                                point.y += Mathf.Max(0f, step) * lowerBody * 0.016f;
                            }
                            moved[vertex] = point;
                        }
                        if (pair.Key == AnimationType.Death)
                        {
                            float lift = idle.bounds.min.y - moved.Min(point => point.y);
                            for (int vertex = 0; vertex < moved.Length; vertex++) moved[vertex].y += lift;
                        }
                        mesh = MachineMesh($"{actorId}_{pair.Key}_{i}", moved, uv, triangles);
                    }
                    frames.SetValue(native.CreateFrame(original, mesh), i);
                }
            }
            return packed;
        }

        private static Mesh MachineMesh(string name, Vector3[] points, Vector2[] uv, int[] triangles)
        {
            var mesh = new Mesh { name = name, vertices = points, uv = uv, triangles = triangles };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            mesh.UploadMeshData(markNoLongerReadable: true);
            return mesh;
        }

        [HarmonyPatch(typeof(CreatureFactory), nameof(CreatureFactory.CreateCreature3dView))]
        private static class RefreshSavedDeployableActor
        {
            private static void Prefix(Transform rootMotionBone, ref string actorId)
            {
                if (!_nativeActorIdentityReady) return;
                var data = rootMotionBone == null ? null : rootMotionBone.GetComponent<Monster>()?.CreatureData;
                if (data != null && MachineActorsByRole.TryGetValue(data.MobClassId, out var deployedActor))
                {
                    data.ActorId = actorId = deployedActor;
                }
            }
        }

        [HarmonyPatch(typeof(Creature3dView), "RefreshWeapon")]
        private static class UseIntegralMachineEmitter
        {
            private static bool Prefix(string id, Creature3dView __instance, ActorDescriptor ____descriptor,
                MeshRenderer ____meshRenderer, ref Transform ____muzzleTransform, bool ____isCorpse)
            {
                if (!_nativeMachineEmitterReady || !MachineVisuals.TryGetValue(____descriptor, out var machine) || id != machine.Weapon)
                {
                    return true;
                }

                __instance.AnimatorController.SetGrip(HandsGrip.BareHands, ____isCorpse);
                if (____muzzleTransform == null)
                {
                    ____muzzleTransform = new GameObject("Integral muzzle").transform;
                    ____muzzleTransform.SetParent(____meshRenderer.transform, worldPositionStays: false);
                    ____muzzleTransform.localPosition = machine.Muzzle;
                }
                return false;
            }
        }
    }
}
