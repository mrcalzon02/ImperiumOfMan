using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ImperiumOfMan
{
    public static partial class Plugin
    {
        private sealed class ActualPage(ActualField[] fields)
        {
            internal bool Save(Dictionary<string,object> values, out string feedback) =>
                SaveActualSettings(fields, values, out feedback);
        }
        private static bool _actualInputPatchInstalled;

        private static void RegisterActualMcmPages(Assembly mcm, Type valueType, Type listType,
            Type callbackType, MethodInfo register)
        {
            if (!_actualReady) return;
            Type rangeInt = mcm.GetType("ModConfigMenu.Implementations.RangeConfig" + (char)96 + "1", true).MakeGenericType(typeof(int));
            Type rangeFloat = mcm.GetType("ModConfigMenu.Implementations.RangeConfig" + (char)96 + "1", true).MakeGenericType(typeof(float));
            Type dropdown = mcm.GetType("ModConfigMenu.Implementations.DropdownConfig", true);
            Type colorType = mcm.GetType("ModConfigMenu.Objects.ConfigValue", false);
            InstallActualNumericInputPatch(mcm);
            foreach (var category in ActualFields.GroupBy(f => f.Page))
            {
                // Keep individual equipment/recipe sections together and
                // limit the number of large ingredient selectors per page.
                int limit = category.Key is "Recipes" or "Workshops" ? 48 : 96;
                var pages = new List<List<ActualField>>();
                var page = new List<ActualField>();
                foreach (var group in category.GroupBy(f => f.Section))
                {
                    if (page.Count > 0 && page.Count + group.Count() > limit)
                    { pages.Add(page); page = new List<ActualField>(); }
                    page.AddRange(group);
                }
                if (page.Count > 0) pages.Add(page);
                for (int i = 0; i < pages.Count; i++)
                {
                    string pageName = "IOM - " + category.Key + (pages.Count > 1 ?
                        " " + (i + 1).ToString("00", CultureInfo.InvariantCulture) : "");
                    if (RegisteredImperiumOptionPages.Contains(pageName)) continue;
                    try
                    {
                        var rows = (IList)Activator.CreateInstance(listType);
                        foreach (var f in pages[i])
                        {
                            string section = f.Section.StartsWith("item.", StringComparison.Ordinal) ||
                                f.Section.StartsWith("iom.mcm.", StringComparison.Ordinal) ? f.Section :
                                RegisterImperiumMcmCaption("actual.section." + f.Section, f.Section);
                            string label = RegisterImperiumMcmCaption("actual.label." + f.Key, f.Label);
                            object value = f.UiValue(ActualValue(_actualSaved, f.Key)), baseline = f.UiValue(f.Default);
                            object row;
                            if (f.Choices != null)
                                row = Activator.CreateInstance(dropdown, f.Key, value, section, baseline, f.Tip,
                                    label, f.Choices.Cast<object>().ToList());
                            else if (f.IsColor)
                            {
                                if (colorType == null) continue;
                                row = Activator.CreateInstance(colorType, f.Key, value, section, baseline, f.Tip, label);
                            }
                            else
                                row = f.Whole
                                    ? Activator.CreateInstance(rangeInt, f.Key, value, baseline, (int)f.Min, (int)f.Max, section, f.Tip, label)
                                    : Activator.CreateInstance(rangeFloat, f.Key, value, baseline, (float)f.Min, (float)f.Max, section, f.Tip, label);
                            if (!valueType.IsInstanceOfType(row)) throw new InvalidOperationException("Incompatible MCM direct row.");
                            rows.Add(row);
                        }
                        var handler = new ActualPage(pages[i].ToArray());
                        var method = typeof(ActualPage).GetMethod(nameof(ActualPage.Save), BindingFlags.Instance | BindingFlags.NonPublic);
                        register.Invoke(null, new object[] { pageName, rows, Delegate.CreateDelegate(callbackType, handler, method) });
                        RegisteredImperiumOptionPages.Add(pageName);
                    }
                    catch (Exception e) { Debug.LogWarning("[IOM actual MCM] Page " + pageName + ": " + e); }
                }
            }
        }

        // MCM 1.7.1 exposes a numeric text box beside its slider. For our
        // absolute fields retain the native text entry, remove the visual
        // bar, and preserve full decimal precision. Never touch other mods.
        private static void InstallActualNumericInputPatch(Assembly mcm)
        {
            if (_actualInputPatchInstalled) return;
            try
            {
                var type = mcm.GetType("ModConfigMenu.ModConfigMenu", false);
                var method = type?.GetMethod("CreateRangeControl", BindingFlags.Instance | BindingFlags.NonPublic);
                var patch = typeof(Plugin).GetMethod(nameof(ActualNumericInput), BindingFlags.Static | BindingFlags.NonPublic);
                if (method == null || method.ReturnType != typeof(GameObject)) return;
                new Harmony(HarmonyId).Patch(method, postfix: new HarmonyMethod(patch));
                _actualInputPatchInstalled = true;
            }
            catch (Exception e) { Debug.LogWarning("[IOM actual MCM] Using native numeric input: " + e.Message); }
        }

        private static void ActualNumericInput(object __0, GameObject __result)
        {
            if (__result == null || __0 == null) return;
            try
            {
                string key = __0.GetType().GetProperty("Key")?.GetValue(__0) as string;
                if (key == null || !ActualFieldIndex.TryGetValue(key, out var f) || !f.IsNumber) return;
                var input = __result.GetComponentInChildren<TMP_InputField>(true);
                var slider = __result.GetComponentInChildren<Slider>(true);
                if (input == null || slider == null) return;
                var method = __0.GetType().GetMethod("SetUnstoredValue")?.MakeGenericMethod(f.Whole ? typeof(int) : typeof(float));
                if (method == null) return;
                string accepted = ActualValue(_actualSaved, key);
                input.SetTextWithoutNotify(NumberText(f.UiValue(accepted)));
                input.contentType = f.Whole ? TMP_InputField.ContentType.IntegerNumber : TMP_InputField.ContentType.DecimalNumber;
                input.onEndEdit.RemoveAllListeners();
                input.onEndEdit.AddListener(raw =>
                {
                    try
                    {
                        string parsed = f.Validate(raw);
                        method.Invoke(__0, new[] { f.UiValue(parsed) });
                        accepted = parsed;
                    }
                    catch (Exception) { /* invalid input is restored, never silently clamped */ }
                    input.SetTextWithoutNotify(NumberText(f.UiValue(accepted)));
                    // MCM's native manual-focus handler also re-enables the
                    // game input controller. Keep that behavior.
                    var menu = mcmMenuType(__0.GetType().Assembly);
                    try { menu?.GetMethod("OnManualTextFocus", BindingFlags.Static | BindingFlags.NonPublic)?.Invoke(null, new object[] { true }); }
                    catch (Exception e) { Debug.LogWarning("[IOM actual MCM] Focus release: " + e.Message); }
                });
                slider.gameObject.SetActive(false);
                // Expand the existing manual numeric control into the space
                // previously occupied by the slider. The actual number stays
                // legible even for large durability or recipe quantities.
                Transform entry = input.transform;
                while (entry.parent != null && entry.parent != slider.transform.parent &&
                    entry.parent != __result.transform) entry = entry.parent;
                if (entry.parent == slider.transform.parent && entry is RectTransform rect)
                {
                    rect.anchorMin = Vector2.zero;
                    rect.anchorMax = Vector2.one;
                    rect.offsetMin = new Vector2(4, 2);
                    rect.offsetMax = new Vector2(-4, -2);
                }
            }
            catch (Exception e) { Debug.LogWarning("[IOM actual MCM] Native numeric fallback: " + e.Message); }
        }

        private static Type mcmMenuType(Assembly assembly) =>
            assembly.GetType("ModConfigMenu.ModConfigMenu", false);
    }
}
