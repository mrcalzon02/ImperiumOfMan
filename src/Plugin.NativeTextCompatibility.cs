using System;
using System.Reflection;
using TMPro;
using UnityEngine;

namespace ImperiumOfMan
{
    public static partial class Plugin
    {
        private static readonly PropertyInfo NativeWrapMode = typeof(TMP_Text).GetProperty("textWrappingMode");
        private static readonly PropertyInfo LegacyWrapEnabled = typeof(TMP_Text).GetProperty("enableWordWrapping");
        private static bool _textWrapWarning;

        private static void SetNativeTextWrapping(TMP_Text text, bool enabled)
        {
            if (text == null) return;
            try
            {
                if (NativeWrapMode?.CanWrite == true && NativeWrapMode.PropertyType.IsEnum)
                {
                    string name = enabled ? "Normal" : "NoWrap";
                    if (Enum.IsDefined(NativeWrapMode.PropertyType, name))
                    {
                        NativeWrapMode.SetValue(text, Enum.Parse(NativeWrapMode.PropertyType, name), null);
                        return;
                    }
                }
            }
            catch (Exception error)
            {
                if (!_textWrapWarning)
                    Debug.LogWarning("[Cvar_ImperiumOfMan] Native text wrapping mode unavailable: " + error.GetType().Name);
                _textWrapWarning = true;
            }
            try
            {
                if (LegacyWrapEnabled?.CanWrite == true && LegacyWrapEnabled.PropertyType == typeof(bool))
                {
                    LegacyWrapEnabled.SetValue(text, enabled, null);
                    return;
                }
            }
            catch (Exception error)
            {
                if (!_textWrapWarning)
                    Debug.LogWarning("[Cvar_ImperiumOfMan] Legacy text wrapping unavailable: " + error.GetType().Name);
                _textWrapWarning = true;
            }
            if (!_textWrapWarning)
                Debug.LogWarning("[Cvar_ImperiumOfMan] Text wrapping APIs absent; retain native layout defaults.");
            _textWrapWarning = true;
        }
    }
}
