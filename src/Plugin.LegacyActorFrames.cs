using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using MGSC;
using UnityEngine;

namespace ImperiumOfMan
{
    public static partial class Plugin
    {
        // No compile-time dependency on the removed PackedActorMesh or
        // MeshFrameData. Only the audited stable layout is written. Other
        // native formats retain their complete donor actor and animation.
        private sealed class LegacyActorFrames
        {
            private readonly object _native;
            private readonly MemberInfo _loaded, _bones, _grips, _frameMesh, _bonePositions, _skin;
            internal readonly List<Texture> Skin = new();
            private readonly Type _packedType, _frameType, _animationMapType;
            internal readonly Dictionary<AnimationType, Array> Animations = new();

            private LegacyActorFrames(ActorDescriptor donor)
            {
                _loaded = FindBehaviorMember(typeof(ActorDescriptor), "LoadedMesh");
                _native = ReadBehaviorMember(donor, _loaded);
                _packedType = _native?.GetType();
                if (_packedType?.Name != "PackedActorMesh") throw new NotSupportedException("Legacy actor pack absent");
                _bones = FindBehaviorMember(_packedType, "BonesIds");
                _grips = FindBehaviorMember(_packedType, "GripAnimationMeshes");
                var grips = ReadBehaviorMember(_native, _grips) as IDictionary;
                var animations = grips?[HandsGrip.BareHands] as IDictionary;
                _animationMapType = animations?.GetType();
                if (animations == null || !CanWrite(_loaded) || !CanWrite(_bones))
                    throw new NotSupportedException("Legacy actor storage changed");
                foreach (DictionaryEntry entry in animations)
                {
                    if (!(entry.Key is AnimationType animation) || !(entry.Value is Array frames) ||
                        frames.Rank != 1 || frames.Length == 0)
                        throw new NotSupportedException("Legacy animation entry changed");
                    Animations.Add(animation, frames);
                }
                if (!Animations.TryGetValue(AnimationType.Idle, out var idle))
                    throw new NotSupportedException("Legacy idle animation absent");
                _frameType = idle.GetType().GetElementType();
                if (_frameType?.Name != "MeshFrameData") throw new NotSupportedException("Legacy frame type changed");
                _frameMesh = FindBehaviorMember(_frameType, "FrameMesh");
                _bonePositions = FindBehaviorMember(_frameType, "BonePositions");
                if (BehaviorMemberType(_frameMesh) != typeof(Mesh) || !CanWrite(_frameMesh) ||
                    !CanWrite(_bonePositions))
                    throw new NotSupportedException("Legacy mesh frame bindings changed");
                _skin = FindBehaviorMember(typeof(ActorDescriptor), "_skin");
                var skinSource = ReadBehaviorMember(donor, FindBehaviorMember(typeof(ActorDescriptor), "Skin")) as IEnumerable;
                if (!CanWrite(_skin) || BehaviorMemberType(_skin) != typeof(List<Texture>) || skinSource == null)
                    throw new NotSupportedException("Legacy actor skin storage changed");
                foreach (object texture in skinSource)
                {
                    if (!(texture is Texture value) || value == null)
                        throw new NotSupportedException("Invalid legacy actor skin");
                    Skin.Add(value);
                }
                if (Skin.Count == 0) throw new NotSupportedException("Missing legacy actor skin");
                // Preflight the full array structure before generating any meshes.
                foreach (var frames in Animations.Values)
                {
                    if (frames.GetType().GetElementType() != _frameType)
                        throw new NotSupportedException("Mixed native frame types");
                    for (int i = 0; i < frames.Length; i++)
                        if (MeshAt(frames, i) == null)
                            throw new NotSupportedException("Missing legacy pose mesh");
                }
                // Verify constructor and dictionary initialization without modifying donor.
                CreatePacked(out _);
            }

            internal static bool TryRead(ActorDescriptor donor, out LegacyActorFrames result)
            {
                try { result = new LegacyActorFrames(donor); return true; }
                catch (Exception error)
                {
                    result = null;
                    Debug.LogWarning("[Cvar_ImperiumOfMan] Custom actor format unavailable: " + error.GetType().Name);
                    return false;
                }
            }

            private static bool CanWrite(MemberInfo member) =>
                member is PropertyInfo p ? p.CanWrite : member is FieldInfo f && !f.IsInitOnly;

            private static void Set(object instance, MemberInfo member, object value)
            {
                if (member is PropertyInfo p) p.SetValue(instance, value, null);
                else if (member is FieldInfo f) f.SetValue(instance, value);
                else throw new NotSupportedException("Native actor binding missing");
            }

            internal Mesh MeshAt(Array frames, int index) =>
                ReadBehaviorMember(frames.GetValue(index), _frameMesh) as Mesh;

            internal Array NewFrames(Array donor) => Array.CreateInstance(_frameType, donor.Length);

            internal object CreateFrame(object donor, Mesh mesh)
            {
                var frame = Activator.CreateInstance(_frameType);
                Set(frame, _frameMesh, mesh);
                Set(frame, _bonePositions, ReadBehaviorMember(donor, _bonePositions));
                return frame;
            }

            internal object CreatePacked(out IDictionary animations)
            {
                var packed = Activator.CreateInstance(_packedType);
                Set(packed, _bones, ReadBehaviorMember(_native, _bones));
                var grips = ReadBehaviorMember(packed, _grips) as IDictionary;
                if (grips == null) throw new NotSupportedException("Native grip collection not initialized");
                animations = (IDictionary)Activator.CreateInstance(_animationMapType);
                grips.Add(HandsGrip.BareHands, animations);
                return packed;
            }

            internal void Assign(ActorDescriptor actor, object packed, List<Texture> textures)
            {
                // Both bindings were checked before generating a mesh. Keep
                // native descriptor fields paired with the matching mesh UVs.
                Set(actor, _loaded, packed);
                Set(actor, _skin, textures);
            }
        }
    }
}
