using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using HarmonyLib;
using MGSC;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using ImperiumOfMan.QuestTracking;

namespace ImperiumOfMan
{
    public static partial class Plugin
    {
        private const int QuestTrackerLayer = 29010;
        private static QuestTrackerWindow _questTrackerWindow;
        private static int _questTrackerClosedFrame = -1;
        private static float _questTrackerRetryAt;

        [Hook(ModHookType.SpaceUpdateAfterGameLoop)]
        public static void ShowQuestTrackerTab(IModContext context)
        {
            if (!QuestTrackerEnabled || Time.unscaledTime < _questTrackerRetryAt)
                return;
            var space = SingletonMonoBehaviour<SpaceGameMode>.Instance;
            if (space == null || (_questTrackerWindow != null && _questTrackerWindow.Owner == space) ||
                !QuestTrackerContextVisible())
                return;

            RemoveQuestTracker();
            var root = new GameObject("Imperium Quest Tracker", typeof(RectTransform), typeof(Canvas),
                typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = QuestTrackerLayer;
            root.GetComponent<CanvasScaler>().uiScaleMode = CanvasScaler.ScaleMode.ConstantPixelSize;
            try
            {
                var window = root.AddComponent<QuestTrackerWindow>();
                window.Initialize(space);
                _questTrackerWindow = window;
                Debug.Log("[Cvar_ImperiumOfMan] Quest tracker tab attached to space UI");
            }
            catch (Exception error)
            {
                root.SetActive(false);
                UnityEngine.Object.Destroy(root);
                _questTrackerRetryAt = Time.unscaledTime + 5f;
                Debug.LogError("[Cvar_ImperiumOfMan] Quest tracker tab initialization failed: " + error);
            }
        }

        private static bool QuestTrackerContextVisible() => UI.IsShowing<SpaceshipScreen>()
            ? !UI.IsAnyShowing(typeof(SpaceshipScreen), typeof(MagnumModuleTechTreeWindow))
            : UI.IsShowing<SpaceHudScreen>() && !UI.IsAnyShowing(typeof(SpaceHudScreen));

        private static void RemoveQuestTracker()
        {
            if (_questTrackerWindow == null) return;
            var window = _questTrackerWindow;
            _questTrackerWindow = null;
            window.Close();
            window.gameObject.SetActive(false);
            UnityEngine.Object.Destroy(window.gameObject);
        }

        [HarmonyPatch(typeof(MGSC.UI), nameof(MGSC.UI.Process))]
        private static class QuestTrackerInputOwnership
        {
            private static bool Prefix(ref bool interruptProcessing)
            {
                if ((_questTrackerWindow == null || !_questTrackerWindow.Expanded) && _questTrackerClosedFrame != Time.frameCount)
                    return true;
                interruptProcessing = true;
                return false;
            }
        }

        private sealed class QuestTrackerHover : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
        {
            internal Action Enter, Exit;
            public void OnPointerEnter(PointerEventData e) => Enter?.Invoke();
            public void OnPointerExit(PointerEventData e) => Exit?.Invoke();
        }

        private sealed class QuestItemHover : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
        {
            internal BasePickupItemRecord Record;
            internal BasePickupItem Item;
            private TooltipFactory _factory;
            private Canvas _tooltipCanvas;
            private bool _previousOverrideSorting;
            private int _previousSortingOrder;

            public void OnPointerEnter(PointerEventData e)
            {
                if (_tooltipCanvas != null) return;
                var factory = SingletonMonoBehaviour<TooltipFactory>.Instance;
                var tooltip = factory == null ? null : factory.GetComponentInChildren<PropertiesTooltip>(true);
                if (tooltip == null) return;
                if (Item == null)
                {
                    factory.BuildItemTooltip(Record);
                    tooltip.ForceRefresh(e.position);
                }
                else factory.BuildItemTooltip(Item, e.position);

                _factory = factory;
                _tooltipCanvas = tooltip.GetComponent<Canvas>();
                if (_tooltipCanvas == null)
                {
                    var parentCanvas = tooltip.GetComponentInParent<Canvas>();
                    _tooltipCanvas = tooltip.gameObject.AddComponent<Canvas>();
                    if (parentCanvas != null)
                        _tooltipCanvas.additionalShaderChannels = parentCanvas.additionalShaderChannels;
                }
                _previousOverrideSorting = _tooltipCanvas.overrideSorting;
                _previousSortingOrder = _tooltipCanvas.sortingOrder;
                _tooltipCanvas.overrideSorting = true;
                _tooltipCanvas.sortingOrder = QuestTrackerLayer + 1;
            }

            public void OnPointerExit(PointerEventData e) => Clear();
            private void OnDisable() => Clear();

            private void Clear()
            {
                if (_factory != null) _factory.HideTooltip();
                _factory = null;
                if (_tooltipCanvas == null) return;
                _tooltipCanvas.sortingOrder = _previousSortingOrder;
                _tooltipCanvas.overrideSorting = _previousOverrideSorting;
                _tooltipCanvas = null;
            }
        }

        // A viewport-sized graph root avoids ScrollRect's giant-content bounds
        // and clipping failure. Layout coordinates are projected into this
        // bounded root; the existing graph topology and node clicks are retained.
        private sealed class QuestGraphPan : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler, IScrollHandler
        {
            internal Action<Vector2> Move;
            internal Action<float> Zoom;
            internal Func<float> CanvasScale;
            public void OnBeginDrag(PointerEventData e) { }
            public void OnEndDrag(PointerEventData e) { }
            public void OnDrag(PointerEventData e)
                => Move?.Invoke(e.delta / Mathf.Max(.01f, CanvasScale?.Invoke() ?? 1f));
            public void OnScroll(PointerEventData e)
            {
                if (Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl))
                    Zoom?.Invoke(Mathf.Pow(1.15f, e.scrollDelta.y));
                else Move?.Invoke(new Vector2(-e.scrollDelta.x, -e.scrollDelta.y) * 42f);
            }
        }

        private sealed class QuestTrackerWindow : MonoBehaviour
        {
            private const int PageSize = 120;
            private static readonly Color Background = new Color32(10, 14, 12, 248),
                Recess = new Color32(4, 10, 8, 250), Border = new Color32(58, 121, 102, 255),
                TextColor = new Color32(151, 191, 144, 255), Accent = new Color32(255, 253, 184, 255);
            internal SpaceGameMode Owner { get; private set; }
            internal bool Expanded => _expanded;
            private bool _expanded;
            private RectTransform _panel, _tab, _graphContent, _graphView, _detailContent;
            private ScrollRect _detailScroll;
            private sealed class GraphItem
            {
                internal RectTransform Rect;
                // Top-left graph units, positive y downward. The actual
                // RectTransform is positioned only after the viewport is laid out.
                internal Vector2 Position, Size;
                internal string QuestKey;
                internal bool Heading, Segment;
                internal Vector2 End;
            }
            private readonly List<GraphItem> _graphItems = new();
            private Vector2 _graphPan, _graphExtent = new Vector2(400, 180);
            private bool _focusOnLayout;
            private string _focusedKey;
            private Vector2 _lastViewportSize;
            private int _visibleQuestCards;
            private TextMeshProUGUI _count, _hover, _factionLabel, _statusLabel;
            private TMP_InputField _search;
            private IReadOnlyList<QuestTrackerEntry> _catalog = Array.Empty<QuestTrackerEntry>();
            private readonly Dictionary<string, string> _canonicalKeys = new(StringComparer.Ordinal);
            private int _page, _factionIndex, _statusIndex;
            private string _selected;
            private string[] _factions = { "" };
            private float _zoom = 1f, _nextRefresh;
            private long _lastRevision;
            private string _signature;
            private GameObject _oldSelection;
            private TMP_FontAsset _font;
            private int _screenWidth, _screenHeight;

            internal void Initialize(SpaceGameMode owner)
            {
                Owner = owner;
                _font = Localization.GetActualFont();
                if (EventSystem.current == null)
                {
                    gameObject.AddComponent<EventSystem>();
                    gameObject.AddComponent<StandaloneInputModule>();
                }
                _tab = Make(transform, "Quest tracker tab", new Vector2(1, .31f), new Vector2(1, .31f));
                _tab.pivot = new Vector2(1, .5f);
                _tab.sizeDelta = new Vector2(116, 40);
                _tab.anchoredPosition = new Vector2(-16, 0);
                var tabLabel = Button(_tab, "QUESTS", Open);
                tabLabel.fontSize = 16;
                SetNativeTextWrapping(tabLabel, false);
                _panel = Stretch(transform, "Quest tracker panel", 8, 8, 8, 8);
                Paint(_panel, Background);
                Outline(_panel, Border);
                Text(At(_panel, "Title", 12, 4, 250, 34), "QUEST CHAINS", 22, Accent);
                Button(At(_panel, "Focus selected quest", 268, 7, 72, 30), "FOCUS", FocusGraphSelection);
                Button(Right(_panel, "Close", 8, 8, 74, 30), "CLOSE", Close);
                Button(Right(_panel, "Refresh", 88, 8, 82, 30), "REFRESH", () => Refresh(true));
                Button(Right(_panel, "Zoom out", 176, 8, 36, 30), "-", () => Zoom(.8f));
                Button(Right(_panel, "Zoom in", 218, 8, 36, 30), "+", () => Zoom(1.25f));
                _count = Text(Right(_panel, "Count", 260, 8, 210, 30), "", 13, TextColor);
                BuildSearch();
                _factionLabel = Button(At(_panel, "Faction", 224, 45, 200, 31), "ALL FACTIONS", () =>
                { _factionIndex = (_factionIndex + 1) % _factions.Length; _page = 0; Draw(false); });
                _statusLabel = Button(At(_panel, "Status", 432, 45, 150, 31), "ALL STATES", () =>
                { _statusIndex = (_statusIndex + 1) % 5; _page = 0; Draw(false); });
                Button(Right(_panel, "Next page", 8, 45, 68, 31), "NEXT", () => { _page++; Draw(false); });
                Button(Right(_panel, "Previous page", 82, 45, 68, 31), "PREV", () => { _page = Math.Max(0, _page - 1); Draw(false); });
                _hover = Text(Stretch(_panel, "Hover help", 12, 8, 12, 0), "", 14, TextColor);
                _hover.rectTransform.anchorMin = new Vector2(0, 0);
                _hover.rectTransform.anchorMax = new Vector2(1, 0);
                _hover.rectTransform.offsetMin = new Vector2(12, 6);
                _hover.rectTransform.offsetMax = new Vector2(-12, 34);
                var graph = Make(_panel, "Graph", new Vector2(0, 0), new Vector2(.72f, 1));
                graph.offsetMin = new Vector2(10, 41); graph.offsetMax = new Vector2(-5, -85);
                Paint(graph, Recess); Outline(graph, Border);
                _graphView = Stretch(graph, "Graph viewport", 3, 3, 3, 3);
                // The viewport clips geometry explicitly below. Do not use
                // RectMask2D on the graph: nested, very large card graphs have
                // previously culled every node despite a populated catalog.
                Paint(_graphView, new Color(0, 0, 0, .001f));
                _graphContent = Stretch(_graphView, "Quest graph content", 0, 0, 0, 0);
                _graphContent.pivot = new Vector2(.5f, .5f);
                _graphContent.offsetMin = _graphContent.offsetMax = Vector2.zero;
                var pan = _graphView.gameObject.AddComponent<QuestGraphPan>();
                pan.Move = delta =>
                {
                    _focusOnLayout = false;
                    _graphPan += new Vector2(-delta.x, delta.y);
                    ApplyGraphViewport();
                };
                pan.Zoom = Zoom;
                pan.CanvasScale = () => GetComponent<Canvas>().scaleFactor;
                var detail = Make(_panel, "Inspector", new Vector2(.72f, 0), new Vector2(1, 1));
                detail.offsetMin = new Vector2(2, 41); detail.offsetMax = new Vector2(-10, -85);
                _detailScroll = Scroll(detail, false, true, out _, out _detailContent);
                _panel.gameObject.SetActive(false);
                Scale();
            }

            private void BuildSearch()
            {
                var root = At(_panel, "Search quests", 12, 45, 204, 31);
                Paint(root, Recess); Outline(root, Border);
                _search = root.gameObject.AddComponent<TMP_InputField>();
                var viewport = Stretch(root, "Search viewport", 7, 3, 7, 3);
                viewport.gameObject.AddComponent<RectMask2D>();
                var input = Text(Stretch(viewport, "Search text", 0, 0, 0, 0), "", 14, TextColor);
                SetNativeTextWrapping(input, false);
                input.overflowMode = TextOverflowModes.Overflow;
                var hint = Text(Stretch(viewport, "Hint", 0, 0, 0, 0), "FIND QUEST", 14, TextColor);
                _search.textViewport = viewport;
                _search.textComponent = input;
                _search.placeholder = hint;
                _search.targetGraphic = root.GetComponent<Image>();
                _search.lineType = TMP_InputField.LineType.SingleLine;
                _search.richText = false;
                _search.onValueChanged.AddListener(_ => { _page = 0; Draw(false); });
            }

            private void Open()
            {
                if (!QuestTrackerEnabled || !QuestTrackerContextVisible()) return;
                _oldSelection = EventSystem.current?.currentSelectedGameObject;
                _expanded = true;
                _tab.gameObject.SetActive(false);
                _panel.gameObject.SetActive(true);
                Refresh(true);
            }

            internal void Close()
            {
                if (!_expanded) return;
                _expanded = false;
                _search?.DeactivateInputField();
                if (_panel != null) _panel.gameObject.SetActive(false);
                if (_tab != null) _tab.gameObject.SetActive(true);
                _questTrackerClosedFrame = Time.frameCount;
                if (EventSystem.current != null)
                    EventSystem.current.SetSelectedGameObject(_oldSelection != null && _oldSelection.activeInHierarchy ? _oldSelection : null);
            }

            private void Scale()
            {
                _screenWidth = Screen.width; _screenHeight = Screen.height;
                GetComponent<CanvasScaler>().scaleFactor = Mathf.Max(.35f, Mathf.Min(Screen.width / 1280f, Screen.height / 720f));
            }

            private void Update()
            {
                if (Owner == null || !Owner.isActiveAndEnabled || !QuestTrackerEnabled)
                { RemoveQuestTracker(); return; }
                if (_screenWidth != Screen.width || _screenHeight != Screen.height)
                {
                    Scale();
                    if (_expanded)
                    {
                        Canvas.ForceUpdateCanvases();
                        ApplyGraphViewport();
                        ShowDetails(_catalog.FirstOrDefault(entry => entry.Key == _selected), preserveScroll: true);
                    }
                }
                bool visible = QuestTrackerContextVisible();
                if (!visible && _expanded) Close();
                bool showTab = visible && !_expanded;
                if (_tab.gameObject.activeSelf != showTab) _tab.gameObject.SetActive(showTab);
                if (!_expanded) return; // no quest enumeration, polling or graph work while collapsed
                if (_focusOnLayout || _lastViewportSize != _graphContent.rect.size) ApplyGraphViewport();
                if (Input.GetKeyDown(KeyCode.Escape)) { Close(); return; }
                if (Input.GetKeyDown(KeyCode.F) && (Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl)))
                    _search.ActivateInputField();
                if (Time.unscaledTime >= _nextRefresh)
                {
                    _nextRefresh = Time.unscaledTime + 2f;
                    Refresh(false);
                }
            }

            private void Refresh(bool force)
            {
                if (!_expanded) return;
                try
                {
                    var catalog = BuildQuestTrackerCatalog();
                    long revision = QuestTrackerApi.Revision;
                    string signature = CatalogSignature(catalog);
                    if (!force && revision == _lastRevision && signature == _signature) return;
                    _lastRevision = revision; _signature = signature; _catalog = catalog;
                    _canonicalKeys.Clear();
                    foreach (var alias in NativeQuestDisplayAliases) _canonicalKeys[alias.Key] = alias.Value;
                    foreach (var q in catalog)
                    {
                        _canonicalKeys[q.Key] = q.Key;
                        if (q.ProviderId != "native" && !string.IsNullOrEmpty(q.Definition.NativeStoryId))
                            _canonicalKeys[QuestTrackerApi.CustomKey(q.ProviderId, q.Definition.Id)] = q.Key;
                    }
                    string oldFaction = _factions[Math.Min(_factionIndex, _factions.Length - 1)];
                    _factions = new[] { "" }.Concat(_catalog.Select(q => q.Definition.FactionId)
                        .Where(s => !string.IsNullOrEmpty(s)).Distinct(StringComparer.Ordinal)
                        .OrderBy(QuestFactionName, StringComparer.OrdinalIgnoreCase)).ToArray();
                    _factionIndex = Math.Max(0, Array.IndexOf(_factions, oldFaction));
                    Draw(!force);
                }
                catch (Exception error)
                {
                    _hover.text = "Quest tracker data unavailable. Refresh to retry.";
                    Debug.LogWarning("[Cvar_ImperiumOfMan] Quest tracker refresh: " + error.Message);
                }
            }

            private static string CatalogSignature(IReadOnlyList<QuestTrackerEntry> catalog)
            {
                var signature = new StringBuilder();
                void Add(string value) => signature.Append(value.Length).Append(':').Append(value);
                void AddGroups(IReadOnlyList<QuestRequirementGroup> groups, QuestState state)
                {
                    signature.Append(groups.Count).Append(';');
                    foreach (var group in groups)
                    {
                        signature.Append((int)group.Mode).Append(';').Append(group.Requirements.Count).Append(';');
                        foreach (var condition in group.Requirements)
                        {
                            Add(condition.Id);
                            Add(condition.Label);
                            Add(condition.RelatedQuestKey);
                            signature.Append((int)condition.Kind).Append(';').Append((int)state.Truth(condition.Id)).Append(';');
                        }
                    }
                }
                void AddItems(IReadOnlyList<QuestTrackerItem> items)
                {
                    signature.Append(items.Count).Append(';');
                    foreach (var item in items)
                    {
                        Add(item.ItemId);
                        Add(item.Quantity ?? "");
                        signature.Append(item.Item == null ? 0 :
                            System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(item.Item)).Append(';');
                    }
                }
                foreach (var entry in catalog)
                {
                    var q = entry.Definition;
                    Add(entry.Key);
                    Add(entry.ProviderId);
                    Add(q.Title);
                    Add(q.Campaign);
                    Add(q.FactionId);
                    Add(q.IconFactionId);
                    Add(q.OpponentFactionId);
                    Add(q.Issuer);
                    Add(q.StationId);
                    Add(q.Objective);
                    Add(q.Details);
                    Add(q.Rewards);
                    Add(entry.State.Reason);
                    Add(entry.Activation);
                    Add(entry.Outcome);
                    Add(entry.RewardPools);
                    signature.Append(q.Order).Append(';').Append((int)entry.State.Status).Append(';')
                        .Append(entry.NativeActivation).Append(';');
                    AddGroups(q.RequirementGroups, entry.State);
                    AddGroups(entry.CompletionGroups, entry.State);
                    AddItems(entry.RequiredItems);
                    AddItems(entry.RewardItems);
                    AddItems(entry.PoolItems);
                }
                return signature.ToString();
            }

            private static string StateName(QuestDisplayStatus s) => s switch
            {
                QuestDisplayStatus.AlternateNotSelected => "Alternate not selected",
                QuestDisplayStatus.Eligible => "Eligible / not offered",
                _ => s.ToString()
            };

            private bool StateMatches(QuestDisplayStatus s) => _statusIndex switch
            {
                1 => s is QuestDisplayStatus.Available or QuestDisplayStatus.Active or QuestDisplayStatus.Eligible,
                2 => s == QuestDisplayStatus.Completed,
                3 => s is QuestDisplayStatus.Locked or QuestDisplayStatus.Blocked or QuestDisplayStatus.AlternateNotSelected,
                4 => s == QuestDisplayStatus.Unknown,
                _ => true
            };

            private string ResolveKey(string key) => _canonicalKeys.TryGetValue(key, out var value) ? value : key;

            private void Draw(bool preserve)
            {
                if (!_expanded) return;
                if (!preserve) { _graphPan = Vector2.zero; _zoom = 1f; }
                _graphItems.Clear();
                string filter = _factions[Math.Min(_factionIndex, _factions.Length - 1)];
                string search = _search.text ?? "";
                var all = _catalog.Where(q => (filter.Length == 0 || q.Definition.FactionId == filter) &&
                    StateMatches(q.State.Status) && (search.Length == 0 || (q.Definition.Title + " " + q.Definition.Campaign +
                    " " + QuestStationName(q.Definition.StationId)).IndexOf(search, StringComparison.OrdinalIgnoreCase) >= 0 ||
                    q.RewardPools.IndexOf(search, StringComparison.OrdinalIgnoreCase) >= 0))
                    .OrderBy(q => QuestFactionName(q.Definition.FactionId), StringComparer.OrdinalIgnoreCase)
                    .ThenBy(q => q.Definition.Campaign, StringComparer.Ordinal)
                    .ThenBy(q => q.Definition.Order == 0 ? int.MaxValue : q.Definition.Order)
                    .ThenBy(q => q.Definition.Title, StringComparer.OrdinalIgnoreCase).ThenBy(q => q.Key, StringComparer.Ordinal).ToArray();
                int pages = Math.Max(1, (all.Length + PageSize - 1) / PageSize);
                _page = Math.Max(0, Math.Min(_page, pages - 1));
                _factionLabel.text = filter.Length == 0 ? "ALL FACTIONS" : QuestFactionName(filter);
                _statusLabel.text = new[] { "ALL STATES", "AVAILABLE / ELIGIBLE", "COMPLETED", "LOCKED / BLOCKED", "UNKNOWN" }[_statusIndex];
                _count.text = all.Length + "/" + _catalog.Count + " quests · " + (_page + 1) + "/" + pages;
                foreach (Transform child in _graphContent)
                { child.gameObject.SetActive(false); Destroy(child.gameObject); }
                var page = all.Skip(_page * PageSize).Take(PageSize).ToArray();
                if (page.Length == 0)
                {
                    _graphExtent = new Vector2(400, 180);
                    var empty = At(_graphContent, "Empty", 12, 12, 350, 40);
                    Text(empty, "No quests match this filter.", 16, TextColor);
                    _graphItems.Add(new GraphItem { Rect = empty, Position = new Vector2(12, 12),
                        Size = new Vector2(350, 40), Heading = true });
                    _focusOnLayout = false;
                    ApplyGraphViewport();
                    ShowDetails(null); return;
                }
                var byKey = page.ToDictionary(q => q.Key, StringComparer.Ordinal);
                var groups = page.Select(q => q.Definition.FactionId + "|" + q.Definition.Campaign).Distinct(StringComparer.Ordinal).ToArray();
                var nodes = page.Select(q => new CraftingGraphLayout.Node
                {
                    Key = q.Key, SortKey = q.Definition.Title,
                    Group = Array.IndexOf(groups, q.Definition.FactionId + "|" + q.Definition.Campaign),
                    Column = q.Definition.Order > 0 ? q.Definition.Order : 0,
                    Width = 194, Height = 64
                }).ToList();
                var nodeMap = nodes.ToDictionary(n => n.Key, StringComparer.Ordinal);
                var edges = new List<CraftingGraphLayout.Edge>();
                var optional = new HashSet<string>(StringComparer.Ordinal);
                var dedup = new HashSet<string>(StringComparer.Ordinal);
                foreach (var q in page)
                    foreach (var group in q.Definition.RequirementGroups.Concat(q.CompletionGroups))
                        foreach (var condition in group.Requirements)
                        {
                            string from = ResolveKey(condition.RelatedQuestKey);
                            if (from == q.Key || !byKey.ContainsKey(from)) continue;
                            string key = from + "->" + q.Key;
                            if (!dedup.Add(key)) continue;
                            edges.Add(new CraftingGraphLayout.Edge { Key = key, From = from, To = q.Key });
                            if (group.Mode == QuestRequirementMode.Any || condition.Kind == QuestRequirementKind.Branch)
                                optional.Add(key);
                        }
                // Bounded relaxation for unordered custom quests. Cyclic and unresolved links remain
                // visible, without a recursive walk or invented ordering from record names.
                for (int pass = 0; pass < Math.Min(nodes.Count, 32); pass++)
                {
                    bool changed = false;
                    foreach (var edge in edges)
                    {
                        var from = nodeMap[edge.From]; var to = nodeMap[edge.To];
                        if (byKey[to.Key].Definition.Order != 0 || to.Column >= 32 || to.Column > from.Column) continue;
                        to.Column = Math.Min(32, from.Column + 1);
                        changed = true;
                    }
                    if (!changed) break;
                }
                // Each campaign lane has its own chronological origin. Global
                // absolute quest numbers otherwise leave unrelated factions
                // separated by thousands of empty logical pixels.
                foreach (var lane in nodes.GroupBy(n => n.Group))
                {
                    var columns = lane.Select(n => n.Column).Distinct().OrderBy(c => c).ToArray();
                    foreach (var node in lane) node.Column = Array.IndexOf(columns, node.Column);
                }
                var layout = CraftingGraphLayout.Arrange(nodes, edges, nodes[0].Key, new CraftingGraphLayout.Point(0, 0));
                float left = layout.Bounds.Left, top = layout.Bounds.Top;
                _graphExtent = new Vector2(Math.Max(400, layout.Bounds.Width + 52), Math.Max(180, layout.Bounds.Height + 52));
                Vector2 Point(float x, float y) => new Vector2(x - left + 26, top - y + 26);
                foreach (var band in layout.Bands)
                {
                    string title = groups[band.Group].Split('|').Last();
                    var at = Point(band.Bounds.Left, band.Bounds.Top);
                    var heading = At(_graphContent, "Faction lane", 0, 0, 500, 24);
                    Text(heading, title, 15, Accent);
                    _graphItems.Add(new GraphItem { Rect = heading, Position = at,
                        Size = new Vector2(500, 24), Heading = true });
                }
                foreach (var e in edges)
                {
                    var col = optional.Contains(e.Key) ? new Color32(157, 143, 90, 230) : new Color32(85, 132, 100, 220);
                    for (int i = 1; i < e.Points.Count; i++)
                        Line(Point(e.Points[i - 1].X, e.Points[i - 1].Y), Point(e.Points[i].X, e.Points[i].Y), col);
                }
                foreach (var node in nodes)
                {
                    var q = byKey[node.Key]; var at = Point(node.Bounds.Left, node.Bounds.Top);
                    var card = At(_graphContent, q.Key, 0, 0, node.Width, node.Height);
                    Node(card, q);
                    _graphItems.Add(new GraphItem { Rect = card, Position = at,
                        Size = new Vector2(node.Width, node.Height), QuestKey = q.Key });
                }
                var selected = page.FirstOrDefault(q => q.Key == _selected) ?? page.FirstOrDefault(q =>
                    q.State.Status == QuestDisplayStatus.Available || q.State.Status == QuestDisplayStatus.Active) ?? page[0];
                _focusedKey = selected.Key;
                _focusOnLayout = !preserve;
                ShowDetails(selected, preserve);
                Canvas.ForceUpdateCanvases();
                ApplyGraphViewport();
            }

            private void FocusGraphSelection()
            {
                _focusedKey = _selected;
                _focusOnLayout = true;
                Canvas.ForceUpdateCanvases();
                ApplyGraphViewport();
            }

            // Same explicit centre-anchor coordinate convention as the
            // functioning crafting graph. No scaled giant child or ScrollRect.
            private void PositionGraphRect(RectTransform rect, Vector2 topLeft, Vector2 size, float scale)
            {
                rect.anchorMin = rect.anchorMax = new Vector2(.5f, .5f);
                rect.pivot = new Vector2(0, 1);
                var view = _graphContent.rect;
                rect.anchoredPosition = new Vector2(view.xMin + topLeft.x, view.yMax - topLeft.y) - view.center;
                rect.localScale = new Vector3(scale, scale, 1);
                rect.localRotation = Quaternion.identity;
                rect.sizeDelta = size;
            }

            private void ApplyGraphViewport()
            {
                if (_graphView == null || _graphContent == null) return;
                var view = _graphContent.rect.size;
                if (view.x <= 1 || view.y <= 1) return;
                _lastViewportSize = view;
                // A filtered graph or newly opened menu must start with a real
                // quest in view. Never use the global extents as the only anchor.
                bool focused = _focusOnLayout;
                if (focused)
                {
                    var anchor = _graphItems.FirstOrDefault(x => x.QuestKey != null && x.QuestKey == _focusedKey)
                        ?? _graphItems.FirstOrDefault(x => x.QuestKey != null);
                    if (anchor != null)
                    {
                        _zoom = Mathf.Clamp(Mathf.Min(1f, (view.x - 32) / Mathf.Max(1f, anchor.Size.x)), .3f, 1f);
                        _graphPan = anchor.Position * _zoom - new Vector2(24, 54);
                    }
                    _focusOnLayout = false;
                }
                _graphPan.x = Mathf.Clamp(_graphPan.x, 0, Mathf.Max(0, _graphExtent.x * _zoom - view.x));
                _graphPan.y = Mathf.Clamp(_graphPan.y, 0, Mathf.Max(0, _graphExtent.y * _zoom - view.y));
                _visibleQuestCards = 0;
                foreach (var item in _graphItems)
                {
                    if (item.Rect == null) continue;
                    var pos = item.Position * _zoom - _graphPan;
                    var size = item.Size * _zoom;
                    bool visible;
                    if (item.Segment)
                    {
                        var end = item.End * _zoom - _graphPan;
                        // CraftingGraphLayout routes orthogonal connections.
                        // Clip line segments before creating visible geometry.
                        if (Mathf.Abs(pos.y - end.y) < .01f)
                        {
                            float x0 = Mathf.Max(2, Mathf.Min(pos.x, end.x));
                            float x1 = Mathf.Min(view.x - 2, Mathf.Max(pos.x, end.x));
                            visible = x1 > x0 && pos.y >= 2 && pos.y <= view.y - 2;
                            if (visible) PositionGraphRect(item.Rect, new Vector2(x0, pos.y - 1), new Vector2(x1 - x0, 2), 1);
                        }
                        else
                        {
                            float y0 = Mathf.Max(2, Mathf.Min(pos.y, end.y));
                            float y1 = Mathf.Min(view.y - 2, Mathf.Max(pos.y, end.y));
                            visible = y1 > y0 && pos.x >= 2 && pos.x <= view.x - 2;
                            if (visible) PositionGraphRect(item.Rect, new Vector2(pos.x - 1, y0), new Vector2(2, y1 - y0), 1);
                        }
                    }
                    else if (item.Heading)
                    {
                        float x = Mathf.Max(2, pos.x);
                        float width = Mathf.Min(size.x, view.x - x - 2);
                        visible = pos.y >= 2 && pos.y + size.y <= view.y - 2 && width > 45 && pos.x + size.x > 2;
                        if (visible) PositionGraphRect(item.Rect, new Vector2(x, pos.y),
                            new Vector2(width / _zoom, item.Size.y), _zoom);
                    }
                    else
                    {
                        // All actual cards are fully within the viewport, so
                        // graphics cannot bleed into the ship or inspector.
                        visible = pos.x >= 1 && pos.y >= 1 &&
                            pos.x + size.x <= view.x - 1 && pos.y + size.y <= view.y - 1;
                        if (visible)
                        {
                            PositionGraphRect(item.Rect, pos, item.Size, _zoom);
                            _visibleQuestCards++;
                        }
                    }
                    if (item.Rect.gameObject.activeSelf != visible) item.Rect.gameObject.SetActive(visible);
                }
                if (focused)
                    Debug.Log("[Cvar_ImperiumOfMan] Quest graph focus " + _focusedKey + " / viewport " +
                        view + " / pan " + _graphPan + " / visible cards " + _visibleQuestCards);
                if (_visibleQuestCards == 0 && _graphItems.Any(item => item.QuestKey != null))
                    _hover.text = "No cards in this view. Drag to pan, or choose FOCUS to return to the selected quest.";
                else if (_hover.text.StartsWith("No cards in this view.", StringComparison.Ordinal))
                    _hover.text = "";
            }

            private void Zoom(float multiplier)
            {
                _focusOnLayout = false;
                float old = _zoom;
                _zoom = Mathf.Clamp(_zoom * multiplier, .3f, 2f);
                var center = _graphContent.rect.size * .5f;
                _graphPan = (_graphPan + center) * (_zoom / old) - center;
                ApplyGraphViewport();
            }

            private void Node(RectTransform rect, QuestTrackerEntry entry)
            {
                var state = entry.State.Status;
                bool bright = state is QuestDisplayStatus.Available or QuestDisplayStatus.Active or QuestDisplayStatus.Eligible;
                bool complete = state == QuestDisplayStatus.Completed;
                Color fill = bright ? new Color32(38, 69, 43, 255) : complete ? new Color32(21, 38, 29, 255) : new Color32(16, 24, 20, 255);
                var image = Paint(rect, fill);
                Outline(rect, bright ? Accent : complete ? Border : new Color32(56, 72, 59, 255));
                var button = rect.gameObject.AddComponent<Button>();
                button.targetGraphic = image;
                button.navigation = new UnityEngine.UI.Navigation { mode = UnityEngine.UI.Navigation.Mode.None };
                button.onClick.AddListener(() => ShowDetails(entry));
                string faction = string.IsNullOrEmpty(entry.Definition.IconFactionId) ? entry.Definition.FactionId : entry.Definition.IconFactionId;
                var descriptor = string.IsNullOrEmpty(faction) ? null : Data.Factions.GetRecord(faction)?.Descriptor;
                var icon = descriptor?.SmallIcon;
                if (icon != null)
                {
                    var im = At(rect, "Faction emblem", 7, 8, 40, 40).gameObject.AddComponent<Image>();
                    im.sprite = icon; im.preserveAspect = true; im.raycastTarget = false;
                    im.color = bright ? Color.white : complete ? new Color(0.65f, .8f, .65f, 1) : new Color(.35f, .4f, .35f, 1);
                }
                else Text(At(rect, "Fallback emblem", 8, 7, 38, 42), "◇", 24, bright ? Accent : TextColor);
                string title = (entry.Definition.Order > 0 ? entry.Definition.Order + ". " : "") + entry.Definition.Title;
                Text(Stretch(rect, "Title", 52, 21, 6, 4), title, 13, bright ? Accent : TextColor);
                Text(At(rect, "State", 52, rect.sizeDelta.y - 20, 138, 18),
                    (complete ? "✓ " : "") + StateName(state), 11, bright ? Accent : TextColor);
                var hover = rect.gameObject.AddComponent<QuestTrackerHover>();
                hover.Enter = () =>
                {
                    bool active = entry.State.Status is QuestDisplayStatus.Active or QuestDisplayStatus.Available;
                    var groups = active ? entry.CompletionGroups : entry.Definition.RequirementGroups;
                    var condition = groups.SelectMany(g => g.Requirements)
                        .FirstOrDefault(c => entry.State.Truth(c.Id) == QuestRequirementTruth.Unmet);
                    string hint = condition?.Label ?? (active ? entry.Definition.Objective : entry.Activation);
                    if (string.IsNullOrWhiteSpace(hint)) hint = entry.State.Reason;
                    _hover.text = string.Join(" · ", new[] { entry.Definition.Title, FirstLine(hint) }
                        .Where(s => !string.IsNullOrWhiteSpace(s)));
                };
                hover.Exit = () => _hover.text = "";
            }

            private void Line(Vector2 start, Vector2 end, Color color)
            {
                if ((end - start).sqrMagnitude < .01f) return;
                var rect = At(_graphContent, "Prerequisite connection", 0, 0, 2, 2);
                Paint(rect, color).raycastTarget = false;
                _graphItems.Add(new GraphItem { Rect = rect, Position = start, End = end, Segment = true });
            }

            private static string FirstLine(string value)
            {
                int end = value.IndexOfAny(new[] { '\r', '\n' });
                return end < 0 ? value : value.Substring(0, end);
            }

            private void ShowDetails(QuestTrackerEntry entry, bool preserveScroll = false)
            {
                float offset = preserveScroll && entry != null && entry.Key == _selected
                    ? Mathf.Max(0, _detailContent.anchoredPosition.y) : 0;
                _selected = entry?.Key;
                for (int index = _detailContent.childCount - 1; index >= 0; index--)
                {
                    var old = _detailContent.GetChild(index).gameObject;
                    old.SetActive(false);
                    Destroy(old);
                }

                Canvas.ForceUpdateCanvases();
                const float inset = 12;
                float width = Mathf.Max(100, _detailScroll.viewport.rect.width - inset * 2);
                float y = 10;
                foreach (var section in QuestDetailSections(entry))
                {
                    if (section.Text.Length > 0)
                    {
                        var rect = At(_detailContent, "Quest text", inset, y, width, 1);
                        var label = Text(rect, section.Text, 15, TextColor);
                        label.alignment = TextAlignmentOptions.TopLeft;
                        label.overflowMode = TextOverflowModes.Overflow;
                        float height = Mathf.Ceil(label.GetPreferredValues(section.Text, width, 0).y);
                        rect.sizeDelta = new Vector2(width, height);
                        y += height;
                    }
                    if (section.Items != null && section.Items.Count > 0)
                        y = DrawQuestItems(section.Items, inset, y + 5, width, ReferenceEquals(section.Items, entry.RequiredItems));
                    y += 11;
                }
                _detailContent.sizeDelta = new Vector2(0, Mathf.Max(80, y + 10));
                float scrollable = _detailContent.rect.height - _detailScroll.viewport.rect.height;
                _detailScroll.StopMovement();
                _detailScroll.verticalNormalizedPosition = scrollable > 0 ? 1 - Mathf.Clamp01(offset / scrollable) : 1;
            }

            private float DrawQuestItems(IReadOnlyList<QuestTrackerItem> items, float inset, float y, float width, bool showNames)
            {
                const float box = 47, gap = 6;
                int perRow = showNames ? 1 : Mathf.Max(1, Mathf.FloorToInt((width + gap) / (box + gap)));
                int shown = 0;
                var itemFactory = SingletonMonoBehaviour<ItemFactory>.Instance;
                if (itemFactory == null) return y;
                foreach (var item in items)
                {
                    if (string.IsNullOrEmpty(item.ItemId)) continue;
                    var record = Data.Items.GetRecord(item.ItemId);
                    var art = record as ItemRecord ?? (record as CompositeItemRecord)?.GetRecord<ItemRecord>();
                    if (art?.ItemDesc == null) continue;
                    var instance = item.Item as BasePickupItem;
                    var descriptor = instance?.View<ItemContentDescriptor>() ?? art.ItemDesc;
                    var sprite = itemFactory.ResolveIcon(descriptor, art.InventoryWidthSize);
                    if (sprite == null) continue;

                    float x = inset + shown % perRow * (box + gap);
                    float top = y + shown / perRow * (box + gap);
                    var tile = At(_detailContent, "Quest item " + item.ItemId, x, top, showNames ? width : box, box);
                    Paint(tile, Background);
                    Outline(tile, Border);
                    var icon = At(tile, "Inventory sprite", 4, 4, box - 8, box - 8).gameObject.AddComponent<Image>();
                    icon.sprite = sprite;
                    icon.preserveAspect = true;
                    icon.raycastTarget = false;
                    if (showNames)
                    {
                        var label = Text(Stretch(tile, "Item name", box + 5, 3, 6, 3),
                            QuestItemName(item.ItemId) + (string.IsNullOrEmpty(item.Quantity) ? "" : "\n" + item.Quantity),
                            13, TextColor);
                        label.alignment = TextAlignmentOptions.MidlineLeft;
                    }
                    else if (!string.IsNullOrEmpty(item.Quantity))
                    {
                        var amount = Text(Stretch(tile, "Item amount", 2, 1, 2, box - 15), item.Quantity, 10, Accent);
                        amount.alignment = TextAlignmentOptions.BottomRight;
                    }

                    var hover = tile.gameObject.AddComponent<QuestItemHover>();
                    hover.Record = record;
                    hover.Item = instance;
                    shown++;
                }
                return y + (shown + perRow - 1) / perRow * (box + gap);
            }

            private static string QuestDetails(QuestTrackerEntry entry) =>
                string.Join("\n\n", QuestDetailSections(entry).Select(section => section.Text)).TrimEnd();

            private static List<(string Text, IReadOnlyList<QuestTrackerItem> Items)> QuestDetailSections(QuestTrackerEntry entry)
            {
                var sections = new List<(string Text, IReadOnlyList<QuestTrackerItem> Items)>();
                if (entry == null)
                {
                    sections.Add(("Select a quest.", null));
                    return sections;
                }
                var q = entry.Definition;
                var text = new List<string> { q.Title, StateName(entry.State.Status) };
                Add(entry.State.Reason);
                FinishSection();

                if (!string.IsNullOrWhiteSpace(entry.Activation) || q.RequirementGroups.Count > 0)
                {
                    text.Add("HOW TO START");
                    Add(entry.Activation);
                    AppendGroups(q.RequirementGroups, entry.NativeActivation);
                    FinishSection();
                }
                if (!string.IsNullOrWhiteSpace(q.Objective) || entry.CompletionGroups.Count > 0)
                {
                    text.Add("OBJECTIVES");
                    Add(q.Objective);
                    AppendGroups(entry.CompletionGroups, false);
                    FinishSection();
                }
                AddSection("DETAILS", q.Details);
                AddSection("QUEST ITEMS", null, entry.RequiredItems);
                AddSection("OUTCOMES", entry.Outcome);
                AddSection("REWARDS", q.Rewards, entry.RewardItems);
                AddSection("REWARD POOLS", entry.RewardPools, entry.PoolItems);

                AddMetadata("Campaign", q.Campaign);
                if (q.FactionId.Length > 0) AddMetadata("Faction", QuestFactionName(q.FactionId));
                if (q.OpponentFactionId.Length > 0) AddMetadata("Opponent", QuestFactionName(q.OpponentFactionId));
                AddMetadata("Issuer", q.Issuer);
                if (q.StationId.Length > 0) AddMetadata("Location", QuestStationName(q.StationId));
                if (entry.ProviderId != "native") AddMetadata("Source", entry.ProviderId);
                FinishSection();
                return sections;

                void Add(string value)
                {
                    if (!string.IsNullOrWhiteSpace(value)) text.Add(value);
                }
                void FinishSection(IReadOnlyList<QuestTrackerItem> items = null)
                {
                    if (text.Count == 0 && !(items?.Count > 0)) return;
                    sections.Add((string.Join("\n", text), items));
                    text.Clear();
                }
                void AddSection(string title, string value, IReadOnlyList<QuestTrackerItem> items = null)
                {
                    if (string.IsNullOrWhiteSpace(value) && !(items?.Count > 0)) return;
                    text.Add(title);
                    Add(value);
                    FinishSection(items);
                }
                void AddMetadata(string title, string value)
                {
                    if (!string.IsNullOrWhiteSpace(value)) text.Add(title + " · " + value);
                }
                void AppendGroups(IEnumerable<QuestRequirementGroup> groups, bool nativeActivation)
                {
                    foreach (var group in groups)
                    {
                        var rows = group.Requirements.Select(FormatCondition).Distinct(StringComparer.Ordinal).ToArray();
                        if (rows.Length > 1)
                            text.Add(group.Mode == QuestRequirementMode.Any ? "Any one of these" : "All of these");
                        text.AddRange(rows);
                    }

                    string FormatCondition(QuestRequirement condition)
                    {
                        string status = entry.State.Truth(condition.Id) switch
                        {
                            QuestRequirementTruth.Met => " (met)",
                            QuestRequirementTruth.Unmet => " (pending)",
                            _ when nativeActivation && condition.Kind == QuestRequirementKind.Branch => "",
                            _ => " (progress unavailable)"
                        };
                        return "• " + condition.Label + status;
                    }
                }
            }

            private ScrollRect Scroll(RectTransform root, bool horizontal, bool vertical, out RectTransform viewport, out RectTransform content)
            {
                Paint(root, Recess); Outline(root, Border);
                viewport = Stretch(root, "Viewport", 3, 3, 3, 3);
                viewport.gameObject.AddComponent<RectMask2D>();
                Paint(viewport, new Color(0, 0, 0, .001f));
                content = Make(viewport, "Content", new Vector2(0, 1), new Vector2(horizontal ? 0 : 1, 1));
                content.pivot = new Vector2(0, 1);
                content.sizeDelta = new Vector2(horizontal ? 400 : 0, 240);
                var scroll = root.gameObject.AddComponent<ScrollRect>();
                scroll.viewport = viewport; scroll.content = content;
                scroll.horizontal = horizontal; scroll.vertical = vertical;
                scroll.movementType = ScrollRect.MovementType.Clamped;
                scroll.scrollSensitivity = 42; scroll.inertia = true;
                return scroll;
            }

            private static RectTransform Make(Transform parent, string name, Vector2 min, Vector2 max)
            {
                var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
                rect.SetParent(parent, false); rect.anchorMin = min; rect.anchorMax = max;
                rect.offsetMin = rect.offsetMax = Vector2.zero; return rect;
            }
            private static RectTransform Stretch(Transform parent, string name, float left, float bottom, float right, float top)
            { var r = Make(parent, name, Vector2.zero, Vector2.one); r.offsetMin = new Vector2(left, bottom); r.offsetMax = new Vector2(-right, -top); return r; }
            private static RectTransform At(Transform parent, string name, float x, float y, float w, float h)
            { var r = Make(parent, name, new Vector2(0, 1), new Vector2(0, 1)); r.pivot = new Vector2(0, 1); r.anchoredPosition = new Vector2(x, -y); r.sizeDelta = new Vector2(w, h); return r; }
            private static RectTransform Right(Transform parent, string name, float x, float y, float w, float h)
            { var r = Make(parent, name, Vector2.one, Vector2.one); r.pivot = Vector2.one; r.anchoredPosition = new Vector2(-x, -y); r.sizeDelta = new Vector2(w, h); return r; }
            private static Image Paint(RectTransform r, Color color) { var im = r.gameObject.AddComponent<Image>(); im.color = color; return im; }
            private static void Outline(RectTransform r, Color color)
            {
                var frame = r.gameObject.AddComponent<UnityEngine.UI.Outline>();
                frame.effectColor = color; frame.effectDistance = new Vector2(1, -1);
            }
            private TextMeshProUGUI Text(RectTransform r, string caption, int size, Color color)
            {
                var t = r.gameObject.AddComponent<TextMeshProUGUI>();
                if (_font != null) t.font = _font;
                t.text = caption ?? ""; Localization.ActualizeFontAndSize(t, TextContext.IgnoreSize);
                t.fontSize = size; t.color = color; t.richText = false; t.raycastTarget = false;
                t.alignment = TextAlignmentOptions.MidlineLeft; SetNativeTextWrapping(t, true);
                t.overflowMode = TextOverflowModes.Truncate;
                return t;
            }
            private TextMeshProUGUI Button(RectTransform r, string caption, Action callback)
            {
                var im = Paint(r, new Color32(18, 38, 25, 255)); Outline(r, Border);
                var b = r.gameObject.AddComponent<Button>(); b.targetGraphic = im;
                b.navigation = new UnityEngine.UI.Navigation { mode = UnityEngine.UI.Navigation.Mode.None };
                b.onClick.AddListener(() => callback());
                var t = Text(Stretch(r, "Label", 3, 2, 3, 2), caption, 13, TextColor);
                t.alignment = TextAlignmentOptions.Midline; return t;
            }
        }
    }
}
