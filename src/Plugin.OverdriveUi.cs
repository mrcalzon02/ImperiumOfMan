using System.Globalization;
using HarmonyLib;
using MGSC;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ImperiumOfMan
{
    public static partial class Plugin
    {
        private const string OverdrivePanelName = "Imperium Overdrive";

        private static bool UsesOverdrive(StarmapScreen map) =>
            OverdriveEnabled && !map._isTradeShuttleMode && !map._travelMetadata.IsInBramfatura;

        private static OverdriveStarmapPanel FindOverdrivePanel(StarmapScreen map) =>
            map.transform.Find(OverdrivePanelName)?.GetComponent<OverdriveStarmapPanel>();

        [HarmonyPatch(typeof(StarmapScreen), "OnEnable")]
        private static class OverdriveStarmapOpened
        {
            private static void Postfix(StarmapScreen __instance)
            {
                var panel = FindOverdrivePanel(__instance);
                if (!UsesOverdrive(__instance))
                {
                    panel?.gameObject.SetActive(false);
                    return;
                }

                panel ??= OverdriveStarmapPanel.Create(__instance);
                panel.Refresh();
                panel.gameObject.SetActive(true);
            }
        }

        [HarmonyPatch(typeof(StarmapScreen), "PanelOnSelected")]
        private static class OverdriveStarmapSelection
        {
            private static void Postfix(StarmapScreen __instance)
            {
                if (UsesOverdrive(__instance))
                {
                    FindOverdrivePanel(__instance)?.Refresh();
                }
            }
        }

        [HarmonyPatch(typeof(StarmapScreen), "RefreshActionButtons")]
        private static class OverdriveDepartureButton
        {
            private static void Postfix(StarmapScreen __instance)
            {
                if (UsesOverdrive(__instance) && !OverdriveCanDepart(__instance._travelMetadata,
                    __instance._spaceTime, __instance._storyTriggers))
                {
                    __instance._departureButton.SetInteractable(false);
                }
            }
        }

        private sealed class OverdriveStarmapPanel : MonoBehaviour
        {
            private static readonly Color PanelColor = new Color32(7, 17, 15, 246);
            private static readonly Color BorderColor = new Color32(55, 114, 97, 255);
            private static readonly Color ControlColor = new Color32(18, 45, 38, 255);
            private static readonly Color TextColor = new Color32(169, 211, 185, 255);
            private static readonly Color MutedColor = new Color32(118, 164, 149, 255);
            private static readonly Color Amber = new Color32(255, 186, 89, 255);
            private static Sprite _heatSprite;

            private StarmapScreen _map;
            private TMP_FontAsset _font;
            private TextMeshProUGUI _speed;
            private Image _heatFill;
            private Image _warning;
            private CommonButton _slower;
            private CommonButton _faster;

            internal static OverdriveStarmapPanel Create(StarmapScreen map)
            {
                // The native route estimate occupies the bottom 19–51 canvas units.
                // Use the same right edge and width, with a gap above that panel.
                var rect = MakeRect(map.transform, OverdrivePanelName, new Vector2(1f, 0f),
                    new Vector2(1f, 0f), new Vector2(-19f, 55f), new Vector2(173f, 60f));
                rect.gameObject.SetActive(false);
                var panel = rect.gameObject.AddComponent<OverdriveStarmapPanel>();
                panel.Build(map);
                return panel;
            }

            private void Build(StarmapScreen map)
            {
                _map = map;
                _font = map._travelEstimationText.font;
                Paint((RectTransform)transform, BorderColor);
                Paint(At(transform, "Surface", 1f, 1f, 171f, 58f), PanelColor);
                Label(At(transform, "Title", 7f, 5f, 92f, 13f), "OVERDRIVE", 10f, TextColor);

                _slower = StepButton("Decrease speed", "−", 104f, -1);
                _speed = Label(At(transform, "Speed multiplier", 122f, 5f, 30f, 14f),
                    "", 11f, TextColor, TextAlignmentOptions.Center);
                _faster = StepButton("Increase speed", "+", 152f, 1);

                Label(At(transform, "Heat label", 7f, 31f, 80f, 12f), "ENGINE HEAT", 9f, MutedColor);
                var track = At(transform, "Heat gauge", 7f, 47f, 159f, 7f);
                Paint(track, ControlColor);
                var fill = MakeRect(track, "Fill", Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero);
                fill.anchorMax = Vector2.up;
                _heatFill = Paint(fill, Amber);

                var warning = At(transform, "Engine heat warning", 142f, 22f, 24f, 24f);
                _heatSprite ??= ReadItemSprite("OverdriveHeat", null);
                _warning = Paint(warning, Amber);
                _warning.sprite = _heatSprite;
                _warning.preserveAspect = true;
                _warning.raycastTarget = true;
                var hint = warning.gameObject.AddComponent<HintTooltipHandler>();
                hint._rawValue = true;
                hint.SetTag("After arrival, wait for engine heat to dissipate before traveling again.\n" +
                    "Advance time from the space view to cool the engines.");
                warning.gameObject.AddComponent<OverdriveWarningFocus>().Hint = hint;
            }

            internal void Refresh(bool speedChanged = false)
            {
                var travel = _map._travelMetadata;
                var time = _map._spaceTime;
                var triggers = _map._storyTriggers;
                int step = OverdriveSpeedStep;
                bool canSelectSpeed = !travel.IsInTravel && !travel.IsMagnumDisabled;
                _speed.text = "×" + (step / 10d).ToString("0.0", CultureInfo.InvariantCulture);
                _slower.SetInteractable(canSelectSpeed && step > OverdriveNeutralStep);
                _faster.SetInteractable(canSelectSpeed && step < OverdriveMaxStep);
                RefreshHeat();

                string destination = _map.SelectedDestinationId;
                if (canSelectSpeed && !string.IsNullOrEmpty(travel.CurrentSpaceObject) &&
                    !string.IsNullOrEmpty(destination) && destination != travel.CurrentSpaceObject &&
                    (step != OverdriveNeutralStep || speedChanged))
                {
                    double neutralHours = TravelSystem.GetTravelHoursBetweenPoints(travel,
                        _map._spaceObjects, travel.CurrentSpaceObject, destination);
                    RefreshRouteEta(OverdriveAdjustTravelHours(neutralHours));
                }

                if (UI.Navigation.Selected == _map._departureButton &&
                    OverdriveIsHeatLocked(travel, time, triggers))
                {
                    UI.Navigation.Select(_map._backButton);
                }
            }

            private void RefreshRouteEta(double hours)
            {
                var estimate = _map._travelEstimationText;
                float gain = StationSystem.GetAverageTravelTechLevelGainPercent(_map._factions,
                    _map._stations, _map._magnumSpaceship, _map._difficulty, hours);
                string percent = FormatHelper.To100Percent(gain, showPlus: true);
                string tech = string.Format(Localization.Get("tooltip.TechLevelAbbreviation"), string.Empty).Trim();
                estimate.text = FormatHelper.ToLocalizedDaysAndHours(hours) + " " +
                    ("(" + percent + " " + tech + ")").WrapInColor(Colors.Green);
                Localization.ActualizeFontAndSize(estimate);
            }

            private void Update()
            {
                if (!RefreshHeat())
                    return;

                Color color = Amber;
                color.a = 0.55f + 0.45f * Mathf.PingPong(Time.unscaledTime * 1.8f, 1f);
                _warning.color = color;
            }

            private bool RefreshHeat()
            {
                double heat = OverdriveHeat(_map._travelMetadata, _map._spaceTime, _map._storyTriggers);
                bool heated = heat > 0d;
                _heatFill.rectTransform.anchorMax = new Vector2((float)(heat / OverdriveHeatCapacity), 1f);
                if (_warning.gameObject.activeSelf != heated)
                    _warning.gameObject.SetActive(heated);
                return heated;
            }

            private CommonButton StepButton(string name, string caption, float x, int delta)
            {
                var rect = At(transform, name, x, 4f, 14f, 15f);
                var background = Paint(rect, ControlColor);
                background.raycastTarget = true;
                var text = Label(At(rect, "Caption", 0f, 0f, 14f, 15f), caption, 12f,
                    TextColor, TextAlignmentOptions.Center);
                var button = rect.gameObject.AddComponent<CommonButton>();
                button.background = background;
                button.captionText = text;
                button.normalCaptionColor = TextColor;
                button.hoverCaptionColor = Color.white;
                button.pressedCaptionColor = Amber;
                button.disabledCaptionColor = new Color32(82, 112, 101, 255);
                button.OnClick += (pressed, _) =>
                {
                    SetOverdriveSpeedStep(OverdriveSpeedStep + delta);
                    Refresh(speedChanged: true);
                    if (UI.Navigation.Selected == pressed && !pressed.IsInteractable)
                        UI.Navigation.Select(delta < 0 ? _faster : _slower);
                };
                return button;
            }

            private TextMeshProUGUI Label(RectTransform rect, string caption, float size, Color color,
                TextAlignmentOptions alignment = TextAlignmentOptions.MidlineLeft)
            {
                var label = rect.gameObject.AddComponent<TextMeshProUGUI>();
                label.font = _font;
                label.text = caption;
                label.fontSize = size;
                label.color = color;
                label.alignment = alignment;
                SetNativeTextWrapping(label, false);
                label.raycastTarget = false;
                return label;
            }

            private static RectTransform At(Transform parent, string name, float x, float y, float width, float height) =>
                MakeRect(parent, name, Vector2.up, Vector2.up, new Vector2(x, -y), new Vector2(width, height));

            private static RectTransform MakeRect(Transform parent, string name, Vector2 anchor, Vector2 pivot,
                Vector2 position, Vector2 size)
            {
                var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
                rect.SetParent(parent, false);
                rect.anchorMin = rect.anchorMax = anchor;
                rect.pivot = pivot;
                rect.anchoredPosition = position;
                rect.sizeDelta = size;
                return rect;
            }

            private static Image Paint(RectTransform rect, Color color)
            {
                var image = rect.gameObject.AddComponent<Image>();
                image.color = color;
                image.raycastTarget = false;
                return image;
            }
        }

        private sealed class OverdriveWarningFocus : Navigable
        {
            internal HintTooltipHandler Hint;

            public override void Select() => Hint.OnPointerEnter(null);
            public override void Diselect() => Hint.OnPointerExit(null);
        }
    }
}
