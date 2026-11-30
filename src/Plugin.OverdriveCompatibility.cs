using System;
using System.Linq;
using HarmonyLib;
using MGSC;
using UnityEngine;

namespace ImperiumOfMan
{
    public static partial class Plugin
    {
        private const string OverdriveSettingKey = "travel.overdrive";
        private const string RedsOptionalTweaksName = "NBKRedSpy_RedsOptionalTweaks";
        private const string RedsShipSpeedOption = "EnableShipSpeedBoost";
        private static bool _overdriveCompatibilityChecked;
        private static bool _overdriveTravelConflict;

        private static bool OverdriveEnabled =>
            _overdriveCompatibilityChecked && OverdriveTravelHookAvailable &&
            !_overdriveTravelConflict && !LegacyConflictGuard.ConflictDetected &&
            ImperialSetting(OverdriveSettingKey, 1) == 1;

        [Hook(ModHookType.AfterBootstrap)]
        public static void CheckOverdriveCompatibility(IModContext context)
        {
            _overdriveTravelConflict = false;
            if (ImperialSetting(OverdriveSettingKey, 1) == 1)
            {
                foreach (UserModLoadEntry entry in context.State.Get<UserMods>().LoadEntries)
                {
                    if (entry.State != UserModLoadState.Loaded || entry.Mod == null)
                        continue;

                    string conflict = OverdriveTravelConflict(entry.Mod);
                    if (conflict == null)
                        continue;

                    _overdriveTravelConflict = true;
                    Debug.Log("[Cvar_ImperiumOfMan] Overdrive disabled by active travel mod: " + conflict);
                    break;
                }
            }
            _overdriveCompatibilityChecked = true;
        }

        private static string OverdriveTravelConflict(UserMod mod)
        {
            switch (mod.SteamItemId)
            {
                case 3548633074UL: return "Ship Speed Boost";
                case 3720231355UL: return "Faster Travel";
                case 3780746579UL: return "Configurable Ship Speed";
                case 3765890479UL: return "TravelAdvanced";
                case 3809434780UL: return "Dead Orbit";
            }

            if (mod.SteamItemId == 3589610029UL ||
                string.Equals(mod.UniqueModName, RedsOptionalTweaksName, StringComparison.OrdinalIgnoreCase))
            {
                return RedsShipSpeedActive(mod) ? "Red's Opt-in Mod Pack / Ship Speed Boost" : null;
            }

            return mod.LoadedAssemblies.Any(assembly =>
                string.Equals(assembly.GetName().Name, "ship_speed", StringComparison.OrdinalIgnoreCase) &&
                assembly.GetType("ship_speed.ExamplePatch", false) != null) ? "Ship Speed Boost" : null;
        }

        private static bool RedsShipSpeedActive(UserMod mod)
        {
            try
            {
                var plugin = mod.LoadedAssemblies
                    .Select(assembly => assembly.GetType("RedsOptionalTweaks.Plugin", false))
                    .FirstOrDefault(type => type != null);
                var config = plugin == null ? null : AccessTools.Property(plugin, "Config")?.GetValue(null);
                if (config == null ||
                    AccessTools.Property(config.GetType(), RedsShipSpeedOption)?.GetValue(config) is not bool enabled)
                {
                    return true;
                }

                if (!enabled || AccessTools.Property(config.GetType(), "ShipSpeedIncrease")?.GetValue(config)
                    is float multiplier && multiplier == 1f)
                {
                    return false;
                }

                var manager = AccessTools.Property(plugin, "DisableManager")?.GetValue(null);
                var check = manager == null ? null : AccessTools.Method(manager.GetType(),
                    "IsFeatureEnabled", new[] { typeof(string), typeof(bool) });

                // Red's applies the distance change directly during config loading.
                // An enabled feature with an unknown API is treated as a conflict.
                return check?.Invoke(manager, new object[] { RedsShipSpeedOption, true }) is not false;
            }
            catch (Exception exception)
            {
                Debug.LogWarning("[Cvar_ImperiumOfMan] Could not read Red's ship speed setting: " + exception.Message);
                return true;
            }
        }
    }
}
