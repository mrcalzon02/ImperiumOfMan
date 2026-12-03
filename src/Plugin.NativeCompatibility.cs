using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using MGSC;
using UnityEngine;

namespace ImperiumOfMan
{
    public static partial class Plugin
    {
        // Core registration patches retain their existing fail-fast behavior.
        // Only explicitly reviewed, independently gated optional adapters may
        // fail closed. Do not silently swallow failures in campaign/save hooks.
        private static bool _nativeSupportTargetingReady;
        private static bool _nativeClassTargetingReady;
        private static bool _nativeCorpseHintReady;
        private static bool _nativeKriegDefenseReady;
        private static bool _nativeActorIdentityReady;
        private static bool _nativeMachineEmitterReady;
        private static bool _nativeRapidDeploymentReady;

        private static readonly string[] SupportTargetPatchNames =
            { "TargetShipSupport", "SupportTargetHint", "ClearSupportTarget",
              "ShipSupportRaidInput", "ShipSupportDrawerInput" };
        private static readonly string[] ClassTargetPatchNames =
            { "ClassTargeting", "ClassTargetHint", "ClearClassTarget" };
        private static readonly string[] CorpseHintPatchNames = { "PreviewRaiseCorpse" };
        private static readonly string[] KriegPatchNames = { "KriegDefensiveBehavior" };
        private static readonly string[] ActorIdentityPatchNames = { "RefreshSavedDeployableActor" };
        private static readonly string[] MachineEmitterPatchNames = { "UseIntegralMachineEmitter" };
        private static readonly string[] RapidDeploymentPatchNames = { "ExtendNativePlacementRange", "AwardRapidDeploymentExperience" };

        private static void InstallVersionTolerantNativePatches()
        {
            var assembly = typeof(Plugin).Assembly;
            var types = assembly.GetTypes();
            var optional = new HashSet<string>(SupportTargetPatchNames.Concat(ClassTargetPatchNames)
                .Concat(CorpseHintPatchNames).Concat(KriegPatchNames)
                .Concat(ActorIdentityPatchNames).Concat(MachineEmitterPatchNames)
                .Concat(RapidDeploymentPatchNames), StringComparer.Ordinal);
            _nativeSupportTargetingReady = _nativeClassTargetingReady =
                _nativeCorpseHintReady = _nativeKriegDefenseReady =
                _nativeActorIdentityReady = _nativeMachineEmitterReady = _nativeRapidDeploymentReady = false;
            var core = new Harmony(HarmonyId);
            foreach (var type in types)
            {
                if (type.DeclaringType == typeof(Plugin) && optional.Contains(type.Name)) continue;
                core.CreateClassProcessor(type).Patch();
            }
            _nativeSupportTargetingReady = InstallOptionalPatchGroup("ship-target", types, SupportTargetPatchNames);
            _nativeClassTargetingReady = InstallOptionalPatchGroup("class-target", types, ClassTargetPatchNames);
            _nativeCorpseHintReady = InstallOptionalPatchGroup("corpse-hint", types, CorpseHintPatchNames);
            _nativeKriegDefenseReady = InstallOptionalPatchGroup("krieg-defense", types, KriegPatchNames);
            _nativeActorIdentityReady = InstallOptionalPatchGroup("actor-identity", types, ActorIdentityPatchNames);
            _nativeMachineEmitterReady = InstallOptionalPatchGroup("machine-emitter", types, MachineEmitterPatchNames);
            _nativeRapidDeploymentReady = InstallOptionalPatchGroup("rapid-deployment", types, RapidDeploymentPatchNames);
            Debug.Log("[Cvar_ImperiumOfMan] Native compatibility Unity=" + Application.unityVersion +
                " support=" + _nativeSupportTargetingReady + " classTarget=" + _nativeClassTargetingReady +
                " corpseHint=" + _nativeCorpseHintReady + " krieg=" + _nativeKriegDefenseReady +
                " allyDelivery=" + NativeAllyDeliveryAvailable() + " floorSpawn=" + NativeFloorSpawnAvailable +
                " actorIdentity=" + _nativeActorIdentityReady + " machineEmitter=" + _nativeMachineEmitterReady +
                " rapidDeployment=" + _nativeRapidDeploymentReady);
        }

        private static MethodInfo ValidateOptionalNativeHook(Type patch)
        {
            Type target;
            string method;
            Type returnType = typeof(void);
            string[] writable = Array.Empty<string>();
            switch (patch.Name)
            {
                case "TargetShipSupport":
                case "ClassTargeting":
                    target = typeof(SelectAbilityTarget); method = "Process"; break;
                case "SupportTargetHint":
                case "ClassTargetHint":
                    target = typeof(SelectAbilityTarget); method = "OnInputModeChanged"; break;
                case "ClearSupportTarget":
                case "ClearClassTarget":
                    target = typeof(SelectAbilityTarget); method = "OnDisable"; break;
                case "ShipSupportRaidInput":
                    target = typeof(DungeonHudScreen); method = "Process"; break;
                case "ShipSupportDrawerInput":
                    target = typeof(MGSC.UI); method = "Process"; break;
                case "PreviewRaiseCorpse":
                    target = typeof(SelectUltimateTarget); method = "Process"; break;
                case "KriegDefensiveBehavior":
                    target = typeof(CreatureSystem); method = "SpawnMonsterFromMobClass";
                    returnType = typeof(Monster); break;
                case "RefreshSavedDeployableActor":
                    target = typeof(CreatureFactory); method = "CreateCreature3dView";
                    returnType = typeof(Creature3dView); writable = new[] { "actorId" }; break;
                case "UseIntegralMachineEmitter":
                    target = typeof(Creature3dView); method = "RefreshWeapon";
                    writable = new[] { "____muzzleTransform" }; break;
                case "ExtendNativePlacementRange":
                    target = typeof(SelectPlaceableTarget); method = "Configure";
                    writable = new[] { "____maxRange" }; break;
                case "AwardRapidDeploymentExperience":
                    target = typeof(ItemInteractionSystem); method = "TryPlaceObject";
                    returnType = typeof(bool); break;
                default:
                    throw new InvalidOperationException("No reviewed contract for " + patch.Name);
            }
            if (!NativeHookContract.TryValidate(target, method, returnType, patch, out var original, out var reason, writable))
                throw new InvalidOperationException(patch.Name + ": " + reason);
            return original;
        }

        private static bool InstallOptionalPatchGroup(string feature, Type[] types, string[] names)
        {
            var owner = new Harmony(HarmonyId + ".optional." + feature);
            try
            {
                // Validate the complete group before changing any native method.
                // A partial success must never turn on an entry point.
                var patches = names.Select(name => types.Single(t => t.DeclaringType == typeof(Plugin) &&
                    t.Name == name)).ToArray();
                var originals = patches.Select(ValidateOptionalNativeHook).ToArray();
                for (int index = 0; index < patches.Length; index++)
                {
                    var patched = owner.CreateClassProcessor(patches[index]).Patch();
                    if (patched == null || patched.Count == 0 ||
                        !owner.GetPatchedMethods().Contains(originals[index]))
                        throw new InvalidOperationException("No verified native hook installed for " + patches[index].Name);
                }
                return true;
            }
            catch (Exception error)
            {
                // Independent Harmony owners ensure rollback cannot remove a
                // core hook or another mod's patch. Feature flags remain false.
                try
                {
                    foreach (var original in owner.GetPatchedMethods().ToArray())
                        owner.Unpatch(original, HarmonyPatchType.All, owner.Id);
                }
                catch (Exception rollback)
                {
                    Debug.LogError("[Cvar_ImperiumOfMan] Optional hook rollback failed: " +
                        feature + " " + rollback.GetType().Name);
                }
                Debug.LogWarning("[Cvar_ImperiumOfMan] Optional feature unavailable: " +
                    feature + " (" + error.GetType().Name + ": " + error.Message + ")");
                return false;
            }
        }

        // Native member access is deliberately restricted to previously audited
        // behavior names. Unknown beta API replacements require actual evidence;
        // do not guess at squad state enum values or issue speculative orders.
        private static MemberInfo FindBehaviorMember(Type type, string name)
        {
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.Public |
                BindingFlags.NonPublic | BindingFlags.DeclaredOnly;
            for (var current = type; current != null; current = current.BaseType)
            {
                var property = current.GetProperty(name, flags);
                if (property != null && property.GetIndexParameters().Length == 0) return property;
                var field = current.GetField(name, flags);
                if (field != null) return field;
            }
            return null;
        }

        private static Type BehaviorMemberType(MemberInfo member) =>
            member is PropertyInfo p ? p.PropertyType : (member as FieldInfo)?.FieldType;

        private static object ReadBehaviorMember(object instance, MemberInfo member) =>
            member is PropertyInfo p ? p.GetValue(instance, null) : (member as FieldInfo)?.GetValue(instance);

        private static bool WritableBehaviorFlag(MemberInfo member) =>
            member is PropertyInfo p ? p.PropertyType == typeof(bool) && p.CanWrite :
            member is FieldInfo f && f.FieldType == typeof(bool) && !f.IsInitOnly;

        private static void WriteBehaviorFlag(object instance, MemberInfo member, bool value)
        {
            if (member is PropertyInfo p) p.SetValue(instance, value, null);
            else if (member is FieldInfo f) f.SetValue(instance, value);
        }

        private static MethodInfo FindLegacyFollow(Type behavior)
        {
            if (behavior == null) return null;
            var methods = behavior.GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
                .Where(m => m.Name == "StartFollowing" && !m.ContainsGenericParameters &&
                    m.GetParameters().Length == 1 &&
                    m.GetParameters()[0].ParameterType.IsAssignableFrom(typeof(Player))).ToArray();
            return methods.Length == 1 ? methods[0] : null;
        }

        private static bool _allyDeliveryChecked;
        private static bool _allyDeliveryAvailable;

        private static bool NativeAllyDeliveryAvailable()
        {
            if (_allyDeliveryChecked) return _allyDeliveryAvailable;
            _allyDeliveryChecked = true;
            try
            {
                var behavior = BehaviorMemberType(FindBehaviorMember(typeof(Monster), "Behaviour"));
                _allyDeliveryAvailable = behavior != null && FindLegacyFollow(behavior) != null &&
                    WritableBehaviorFlag(FindBehaviorMember(behavior, "WaitTransferAtElevator"));
            }
            catch (Exception error)
            {
                Debug.LogWarning("[Cvar_ImperiumOfMan] Ally delivery API unavailable: " + error.GetType().Name);
            }
            return _allyDeliveryAvailable;
        }

        private static void ConfigureLegacyAllyDelivery(Monster ally, Player player)
        {
            try
            {
                var behavior = ReadBehaviorMember(ally, FindBehaviorMember(ally.GetType(), "Behaviour"));
                if (behavior == null) throw new InvalidOperationException("Missing native behavior instance");
                var follow = FindLegacyFollow(behavior.GetType());
                var transfer = FindBehaviorMember(behavior.GetType(), "WaitTransferAtElevator");
                if (follow == null || !WritableBehaviorFlag(transfer))
                    throw new InvalidOperationException("Native ally follow/transfer API changed");
                follow.Invoke(behavior, new object[] { player });
                WriteBehaviorFlag(behavior, transfer, true);
            }
            catch (Exception error)
            {
                // Spawn already succeeded. Preserve native alliance and entity,
                // never retry the pod or duplicate troops on a post-spawn failure.
                _allyDeliveryAvailable = false;
                Debug.LogWarning("[Cvar_ImperiumOfMan] Spawned ally retained; subsequent troop calls disabled: " +
                    error.GetType().Name);
            }
        }

        private static bool _kriegDefenseWarning;
        private static void SetLegacyKriegDefense(Monster monster)
        {
            try
            {
                var behavior = ReadBehaviorMember(monster, FindBehaviorMember(monster.GetType(), "Behaviour"));
                var flag = behavior == null ? null : FindBehaviorMember(behavior.GetType(), "DefenseOnly");
                if (WritableBehaviorFlag(flag))
                {
                    WriteBehaviorFlag(behavior, flag, true);
                    return;
                }
            }
            catch (Exception error)
            {
                if (!_kriegDefenseWarning)
                    Debug.LogWarning("[Cvar_ImperiumOfMan] Krieg legacy defense unavailable: " + error.GetType().Name);
                _kriegDefenseWarning = true;
                return;
            }
            if (!_kriegDefenseWarning)
                Debug.LogWarning("[Cvar_ImperiumOfMan] Krieg native defense flag absent; donor AI retained.");
            _kriegDefenseWarning = true;
        }
    }
}
