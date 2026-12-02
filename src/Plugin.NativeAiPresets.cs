using System;
using System.Reflection;
using MGSC;
using UnityEngine;

namespace ImperiumOfMan
{
    public static partial class Plugin
    {
        // Keep every custom mob's native AI identity independent of vanilla and
        // other IOM roles. Clone the actual loaded donor, not guessed default
        // parameters, so newly introduced native configuration is inherited.
        // The donor's nested collections remain read-only to this registration path.
        private static void RegisterRoleAiPreset(MobClassRecord role, MobClassRecord donor,
            Action<AiPresetRecord> configure)
        {
            if (string.IsNullOrWhiteSpace(donor.AiPresetId))
            {
                if (configure != null)
                    throw new InvalidOperationException("Combat role " + role.Id + " has no native AI preset");
                Debug.LogWarning("[Cvar_ImperiumOfMan] Native AI donor has no preset: " + role.Id);
                return;
            }
            var source = Data.AiPresets.GetRecord(donor.AiPresetId)
                ?? throw new InvalidOperationException("Combat role " + role.Id +
                    " references missing native AI preset " + donor.AiPresetId);
            var preset = (AiPresetRecord)CloneRecordMethod.Invoke(source, null);
            preset.Id = role.Id + "_ai";
            configure?.Invoke(preset);
            StageRecord(Data.AiPresets, preset.Id, preset);
            role.AiPresetId = preset.Id;
        }

        // Beta CreatureSystem.GetBestiaryVisibility accepts "false" as
        // globally visible; native unlock/kill progression still controls the
        // actual roster. Do not force discovery or write bestiary save data.
        private static void ConfigureNativeBestiaryVisibility(MobClassRecord role, string factionCategory)
        {
            if (factionCategory != ItemCategory && factionCategory != ChaosFaction) return;
            // Player-owned utility machines are not new hostile roster entries.
            if (role.Id.EndsWith("_ally", StringComparison.Ordinal)) return;
            var visibility = role.GetType().GetProperty("IgnoreInBestiary", BindingFlags.Instance | BindingFlags.Public);
            if (visibility?.CanWrite != true || visibility.PropertyType != typeof(string)) return;
            try
            {
                visibility.SetValue(role, "false", null);
            }
            catch (Exception error)
            {
                Debug.LogWarning("[Cvar_ImperiumOfMan] Optional bestiary visibility unavailable for " +
                    role.Id + ": " + error.GetType().Name);
            }
        }

        // These are the three legacy settings verified on Steam build 25651594.
        // Do not substitute guessed members for the new action-based schema:
        // when a legacy property no longer exists, preserve the donor's native
        // behavior and report the unresolved mapping.
        private static void ConfigureChaosRoleAi(AiPresetRecord preset, string roleId)
        {
            SetLegacyAiValue(preset, "SomniaBehave", "Ignore");
            SetLegacyAiValue(preset, "PeriodicallySleeps", false);
            if (roleId is ChaosPrince or ChaosFinale)
                SetLegacyAiValue(preset, "MaxAttacksPercent", 0.55f);
        }

        private static void SetLegacyAiValue(AiPresetRecord preset, string member, object value)
        {
            var property = preset.GetType().GetProperty(member, BindingFlags.Instance | BindingFlags.Public);
            if (property == null || !property.CanWrite)
            {
                Debug.LogWarning("[Cvar_ImperiumOfMan] Unmapped legacy AI setting: " + preset.Id + "." + member);
                return;
            }
            object converted = value;
            if (value is string enumName && property.PropertyType.IsEnum)
            {
                if (!Enum.IsDefined(property.PropertyType, enumName))
                {
                    Debug.LogWarning("[Cvar_ImperiumOfMan] Unmapped native AI enum: " + preset.Id + "." + member);
                    return;
                }
                converted = Enum.Parse(property.PropertyType, enumName, false);
            }
            if (!property.PropertyType.IsInstanceOfType(converted))
            {
                Debug.LogWarning("[Cvar_ImperiumOfMan] Changed native AI setting type: " + preset.Id + "." + member);
                return;
            }
            try
            {
                property.SetValue(preset, converted, null);
            }
            catch (TargetInvocationException error)
            {
                Debug.LogWarning("[Cvar_ImperiumOfMan] Native AI setting rejected: " + preset.Id + "." +
                    member + " (" + (error.InnerException ?? error).GetType().Name + ")");
            }
        }
    }
}
