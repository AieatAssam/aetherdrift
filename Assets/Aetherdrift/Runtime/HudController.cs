using System.Collections.Generic;
using System.Linq;
using Aetherdrift.Core;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace Aetherdrift
{
    /// <summary>
    /// The whole interface. Reads the simulation; never changes rules. This file holds the frame: readings, layout and keys.
    /// HudOrders has what can be done, HudSpeech who is talking, HudScreens the cards, the ends, the title and the chapter's name.
    /// </summary>
    [RequireComponent(typeof(UIDocument))]
    public sealed partial class HudController : MonoBehaviour
    {
        UIDocument doc;
        VisualElement root, safe, sheet, card, choices, end, titles, naming, curtain, tooltip, cardLines, endLines, subtitle;
        Label turn, turnKey, orders, isotopes, alloy, signature, camo, sweep, status, log, nodeName, nodeInfo, hint, tooltipText, subtitleSpeaker, subtitleText;
        Button endTurn;
        VisualElement actionRow, special, contacts, pickList, top, foot;
        readonly Dictionary<Button, string> tips = new Dictionary<Button, string>();
        readonly Queue<string> lines = new Queue<string>();
        bool held;

        /// <summary>Real time, because recordings play in real time. The frame clock falls behind when the window is hidden.</summary>
        static float Clock => Time.realtimeSinceStartup;

        /// <summary>True once a card is on screen, which can be a moment after the event was raised.</summary>
        public bool CardVisible => cardOpen != "";
        public bool EndVisible => endOpen != Outcome.None;
        public bool SubtitleVisible => subtitle.style.display == DisplayStyle.Flex;
        /// <summary>Stands in for a notch and home indicator in scripted checks.</summary>
        public static Rect? SafeAreaOverride;
        Rect lastSafe;
        Vector2Int lastScreen;

        GameRoot Root => GameRoot.Instance;
        GameStateManager Game => Root != null ? Root.Game : null;
        string Selected => Root.SelectedNodeId;
        /// <summary>True while the chapter is running and nothing is over it.</summary>
        bool Live => Game.State.Outcome == Outcome.None;

        /// <summary>
        /// The dots an inch at which one unit of the panel is one dot. A phone's panel is as large as on paper. A tablet's is held further
        /// away, and there that made buttons of 36 points and words of 10: on a tablet one unit is a little over one of the system's points.
        /// </summary>
        public static float ReferenceFor(float dpi, bool tablet) => tablet ? Mathf.Min(160f, dpi / 2.2f) : 160f;

        /// <summary>Set to draw the panels at the size another device would (store pictures taken on a Mac).</summary>
        public static float? StandInDpi;

        void OnEnable()
        {
            doc = GetComponent<UIDocument>();
            // A cursor needs less room than a thumb.
            if (!Application.isEditor && !Application.isMobilePlatform) doc.panelSettings.referenceDpi = StandInDpi ?? 215;
            else if (!Application.isEditor) doc.panelSettings.referenceDpi = ReferenceFor(Screen.dpi > 0f ? Screen.dpi : 264f, Journey.Tablet);
            root = doc.rootVisualElement;
            T Q<T>(string n) where T : VisualElement => root.Q<T>(n);
            safe = Q<VisualElement>("safe"); sheet = Q<VisualElement>("sheet"); curtain = Q<VisualElement>("curtain");
            card = Q<VisualElement>("card-layer"); choices = Q<VisualElement>("choices"); end = Q<VisualElement>("end-layer");
            titles = Q<VisualElement>("title-layer"); naming = Q<VisualElement>("chapter-layer");
            tooltip = Q<VisualElement>("tooltip"); tooltipText = Q<Label>("tooltip-text");
            turn = Q<Label>("turn"); turnKey = Q<Label>("turn-key"); isotopes = Q<Label>("isotopes"); alloy = Q<Label>("alloy"); signature = Q<Label>("signature");
            camo = Q<Label>("camo"); sweep = Q<Label>("sweep"); status = Q<Label>("status"); log = Q<Label>("log");
            nodeName = Q<Label>("node-name"); nodeInfo = Q<Label>("node-info"); hint = Q<Label>("hint");
            orders = Q<Label>("orders"); subtitle = Q<VisualElement>("subtitle"); subtitleSpeaker = Q<Label>("subtitle-speaker"); subtitleText = Q<Label>("subtitle-text");
            contacts = Q<VisualElement>("contacts"); actionRow = Q<VisualElement>("action-row"); special = Q<VisualElement>("special"); pickList = Q<VisualElement>("pick-list");
            top = Q<VisualElement>("top"); foot = Q<VisualElement>("foot"); cardLines = Q<VisualElement>("card-lines"); endLines = Q<VisualElement>("end-lines");
            endTurn = Bind("end-turn", EndTurn);
            contactCells = new Cells(this, contacts, "contact", false); actionCells = new Cells(this, actionRow, "action", false, endTurn);
            specialCells = new Cells(this, special, "order", true); pickCells = new Cells(this, pickList, "module", true); choiceCells = new Cells(this, choices, "choice", true);
            BindScreens(); BindMenu();
            root.RegisterCallback<PointerDownEvent>(e => { uiPressed = Time.frameCount; if (e.pointerType != UnityEngine.UIElements.PointerType.mouse) HideTip(); }, TrickleDown.TrickleDown);
            root.RegisterCallback<PointerUpEvent>(_ => uiPressed = Time.frameCount, TrickleDown.TrickleDown);
            foreach (var e in new[] { sheet, subtitle, card.Q<VisualElement>(className: "card"), end.Q<VisualElement>(className: "card"), about.Q<VisualElement>(className: "card"), menu.Q<VisualElement>(className: "card"), help.Q<VisualElement>(className: "card"), pickList, titles, naming }) e.AddToClassList("fade");
            foreach (var e in new VisualElement[] { sweep, log, nodeInfo }) { e.AddToClassList("fade"); e.AddToClassList("still"); }
            root.Query(className: "fade").ForEach(e => Show(e, e.ClassListContains("card"))); // nothing is up until Refresh says so
            foreach (var e in new[] { top, foot, menuButton }) Show(e, false);
            counters = new[] { new Counter(signature), new Counter(camo, "%"), new Counter(isotopes), new Counter(alloy) };
            // A scene that opens behind black must be black in its very first frame.
            DrawCurtain();
        }

        void DrawCurtain()
        {
            curtain.style.opacity = Mathf.SmoothStep(0f, 1f, Journey.Dark); Show(curtain, Journey.Dark > 0f);
            curtain.pickingMode = Journey.Leaving ? PickingMode.Position : PickingMode.Ignore;
        }

        // ---- Soft backings ------------------------------------------------

        readonly List<Texture2D> backings = new List<Texture2D>();
        readonly List<VisualElement> shades = new List<VisualElement>();
        VisualElement solid;
        bool? backedWide;

        /// <summary>Darkness behind a panel, fading out towards its open sides, sliced so the fade keeps its width at any size. It reaches past the panel by <paramref name="out"/> at the sides and <paramref name="over"/> at the open top.</summary>
        VisualElement Back(VisualElement e, float strength, bool left, bool right, bool up, bool down, int across, int along = 64, float side = 0f, float over = 0f)
        {
            int w = across * 2 + 4, h = along * 2 + 4;
            var t = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave };
            float Edge(int at, int feather, bool open) => open ? Mathf.SmoothStep(0f, 1f, at / (float)feather) : 1f;
            var dots = new Color[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                    dots[y * w + x] = new Color(.008f, .02f, .024f, strength * Edge(x, across, left) * Edge(w - 1 - x, across, right) * Edge(h - 1 - y, along, up) * Edge(y, along, down));
            t.SetPixels(dots); t.Apply(false, true); backings.Add(t);
            var shade = new VisualElement { pickingMode = PickingMode.Ignore }; shade.AddToClassList("shade");
            shade.style.backgroundImage = new StyleBackground(t);
            shade.style.unitySliceLeft = shade.style.unitySliceRight = across; shade.style.unitySliceTop = shade.style.unitySliceBottom = along;
            shade.style.left = left ? -side : 0f; shade.style.right = right ? -side : 0f; shade.style.top = up ? -over : 0f; shade.style.bottom = 0f;
            e.Insert(0, shade); shades.Add(shade);
            return shade;
        }

        void BackAll(bool wide)
        {
            if (backedWide == wide) return;
            backedWide = wide;
            foreach (var x in shades) x.RemoveFromHierarchy();
            foreach (var t in backings) Destroy(t);
            backings.Clear(); shades.Clear();
            int across = wide ? 180 : 64; float side = wide ? 125f : 0f;
            Back(top, wide ? .82f : .95f, false, wide, false, true, across, 64, wide ? 90f : 0f);     // light: the star shines through it on a wide screen
            Back(foot, wide ? .90f : .975f, wide, wide, true, false, across, 64, side);
            // Spoken lines stand above the panel, over whatever is there: a lit dock, the face of the Earth.
            Back(root.Q<VisualElement>("subtitle"), .80f, true, true, true, true, 48, 30, 40f, 26f).style.bottom = -22f;
            solid = Back(foot, .84f, wide, wide, true, false, across, 48, side, 30f); Show(solid, false);     // a list is read, not looked through
            foreach (var layer in new[] { card, end, about, menu, help }) Back(layer.Q<VisualElement>(className: "card"), .94f, wide, wide, true, false, across, 64, side);
        }

        /// <summary>How dark the panels make this point of the screen (0 to 1 each way, from the bottom left). A star behind them must dim as if by gas, not turn into a grey disc.</summary>
        public float ShadeAt(Vector2 at)
        {
            if (safe == null || root == null || safe.style.display == DisplayStyle.None) return 0f;
            var size = root.layout.size; var p = new Vector2(at.x * size.x, (1f - at.y) * size.y); float most = 0f;
            foreach (var x in shades)
            {
                bool seen = true; for (var e = x; e != null && seen; e = e.parent) seen = e.resolvedStyle.display != DisplayStyle.None;
                if (!seen) continue;
                var r = x.worldBound; float fall = 34f;      // the disc has a width of its own
                most = Mathf.Max(most, Mathf.Clamp01(1f - Mathf.Max(Mathf.Max(r.xMin - p.x, p.x - r.xMax), Mathf.Max(r.yMin - p.y, p.y - r.yMax)) / fall));
            }
            return most;
        }

        /// <summary>A number that runs to its new value and lights up on the way.</summary>
        sealed class Counter
        {
            readonly Label label; readonly string suffix;
            float shown = -1f, from, at; int goal; bool lit;
            public Counter(Label label, string suffix = "") { this.label = label; this.suffix = suffix; }

            public void Set(int value, bool snap)
            {
                if (snap || shown < 0f) { shown = from = goal = value; at = -1f; Tick(); return; }
                if (value == goal) return;
                from = shown; goal = value; at = Clock;
            }

            public void Tick()
            {
                float t = Mathf.Clamp01((Clock - at) / .35f);
                shown = at < 0f ? goal : Mathf.Lerp(from, goal, 1f - (1f - t) * (1f - t));
                label.text = Mathf.RoundToInt(shown) + suffix;
                bool now = at >= 0f && Clock - at < .5f;
                if (now != lit) { lit = now; label.EnableInClassList("changed", now); }
            }
        }

        Counter[] counters;
        float cardClear;
        bool snapNumbers = true;

        /// <summary>Shows a panel by easing it in, or removes it at once.</summary>
        static void Reveal(VisualElement e, bool on)
        {
            if (on == (e.style.display == DisplayStyle.Flex)) return;
            foreach (var part in new[] { e, e.Q<VisualElement>(className: "card") })
            {
                if (part == null || !part.ClassListContains("fade")) continue;
                part.EnableInClassList("away", on);
                if (on) part.schedule.Execute(() => part.RemoveFromClassList("away")).StartingIn(40);
            }
            Show(e, on);
        }

        Button Bind(string name, System.Action action)
        {
            var b = root.Q<Button>(name);
            b.clicked += () => { if (tookHold != b) action(); };
            Ready(b);
            return b;
        }

        void Ready(Button b)
        {
            b.focusable = false; // Space must always mean End Turn, not "press the last button".
            b.RegisterCallback<PointerEnterEvent>(e => { if (e.pointerType == UnityEngine.UIElements.PointerType.mouse) ShowTip(b); });
            b.RegisterCallback<PointerLeaveEvent>(e => { if (e.pointerType == UnityEngine.UIElements.PointerType.mouse) HideTip(); });
            ReadyHold(b);
        }

        void Start()
        {
            if (Game == null) return;       // the wrong scene for this chapter; the right one is loading
            Root.Changed += Refresh;
            Root.Logged += OnLogged;
            Root.Spoke += OnSpoke;
            Root.Picked += OnPicked;
            Root.Cued += OnCued;
            Refresh();
        }

        void OnDestroy()
        {
            foreach (var t in backings) Destroy(t);
            if (Root == null) return;
            Root.Changed -= Refresh; Root.Logged -= OnLogged; Root.Spoke -= OnSpoke; Root.Picked -= OnPicked; Root.Cued -= OnCued;
        }

        void OnLogged(string line)
        {
            if (Game.Shadow != null && line.StartsWith("The shadow moves") || Game.Walk != null && line.StartsWith("It has gone quiet at")) return;     // the lines above say so all the time
            if (lines.Count == 0 || lines.Last() != line) lines.Enqueue(line);
            logUntil = Clock + 7f;
            while (lines.Count > (Screen.width < Screen.height ? 1 : 2)) lines.Dequeue();
        }

        string whyNot = "";
        float whyUntil, logUntil;

        void ToggleMute() { AudioDirector.Muted = !AudioDirector.Muted; AudioDirector.Sfx("ui_tap"); Refresh(); }

        void Update()
        {
            Journey.Tick(Time.unscaledDeltaTime);
            DrawCurtain();
            if (Game == null) return;
            if (held != GameRoot.Hold) { held = GameRoot.Hold; safe.style.display = held ? DisplayStyle.None : DisplayStyle.Flex; }
            if (held) return;
            ApplySafeArea(); TickHold();
            var k = Keyboard.current;
            if (k != null && k.mKey.wasPressedThisFrame) ToggleMute();
            if (UpdateScreens(k)) return;
            foreach (var c in counters) c.Tick();
            if (CardVisible) cardSeen += Mathf.Min(Time.unscaledDeltaTime, 1f / 30f);
            if (whyNot != "" && Clock > whyUntil) { whyNot = ""; Refresh(); }
            if (lines.Count > 0 && Clock > logUntil) { lines.Clear(); Refresh(); }
            Speak();
            // One voice at a time: the written order waits while somebody is talking.
            orders.EnableInClassList("hushed", SubtitleVisible);
            // A card may use the room under the readings, and no more, so it can never cover them.
            float clear = top.layout.height - top.resolvedStyle.paddingBottom + 4f;
            if (clear > 0f && !Mathf.Approximately(clear, cardClear)) { cardClear = clear; card.style.paddingTop = end.style.paddingTop = clear; }
            if (k == null || Journey.Leaving) return;
            if (k.escapeKey.wasPressedThisFrame) { Escape(); return; }
            if (!Live || MenuUp) return;
            int digit = -1;
            for (int i = 0; i < 9; i++) if (k[Key.Digit1 + i].wasPressedThisFrame) digit = i;
            if (Game.PendingEvent != null)
            {
                if (!CardVisible) { if (digit >= 0 || k.spaceKey.wasPressedThisFrame) cardDue = 0; }
                else if (digit >= 0) choiceCells.Press(digit);
                return;
            }
            // Numbers count along whatever is open: the list, or else the buttons in the order they stand.
            if (digit >= 0)
            {
                if (open != List.None && open != List.Harvest) pickCells.Press(digit);
                else if (!specialCells.Press(digit)) actionCells.Press(digit - specialCells.Count);
            }
            else if (k.spaceKey.wasPressedThisFrame) EndTurn();
            else if (k.dKey.wasPressedThisFrame) actionCells.Press("drift");
            else if (k.lKey.wasPressedThisFrame) actionCells.Press("post");
            else if (k.rKey.wasPressedThisFrame) Toggle(List.Refit);
            else if (k.tabKey.wasPressedThisFrame) SelectNext();
        }

        void SelectNext()
        {
            var ids = contactCells.Keys.ToList();
            if (ids.Count > 0) Root.Select(ids[(ids.IndexOf(Selected) + 1) % ids.Count]);
        }

        void Refresh()
        {
            if (Game == null) return;
            var s = Game.State; var b = Game.Balance; bool play = Journey.Stage == Stage.Play;
            HideTip(); // its button may have gone
            Show(top, play && s.Outcome != Outcome.Ending); Show(foot, play);
            RefreshTitle();
            if (!play) { RefreshMenu(); return; }
            turn.text = s.Turn.ToString(); turnKey.text = $"Turn / {b.TurnsToSurvive}";
            counters[0].Set(Mathf.RoundToInt(s.Signature), snapNumbers); counters[1].Set(Mathf.RoundToInt(Game.Camouflage * 100f), snapNumbers);
            counters[2].Set(s.Isotopes, snapNumbers); counters[3].Set(s.Alloy, snapNumbers); snapNumbers = false;
            // The Apex wants her loud; everywhere else it is a warning.
            signature.EnableInClassList("loud", s.Signature >= 65f && !(Game.Finale is ApexChapter));
            orders.text = $"<color=#9CCDC6>Roe</color>  {Game.Orders}";
            Show(orders, Game.Orders != "" && Game.PendingEvent == null && open == List.None);
            sweep.text = SweepText(); Reveal(sweep, sweep.text != "");
            sweep.EnableInClassList("active", s.Sweep == SweepPhase.Active);
            status.text = StatusText(); Show(status, Live && status.text != "" && open == List.None);
            log.text = string.Join("\n", lines);
            RefreshOrders();
            RefreshCard();
            Reveal(log, lines.Count > 0 && Live && Game.PendingEvent == null && open == List.None);
            RefreshEnd();
            RefreshMenu();
        }

        static void Show(VisualElement e, bool on) => e.style.display = on ? DisplayStyle.Flex : DisplayStyle.None;

        void State(Button b, string blocked, string tip)
        {
            // Kept hoverable while unavailable so the tooltip can explain why.
            b.EnableInClassList("blocked", blocked != null);
            tips[b] = blocked == null ? tip : string.IsNullOrEmpty(tip) || tip == blocked ? blocked : $"{tip}\n<color=#FF8E70>{blocked}</color>";
        }

        /// <summary>A row of buttons that keeps the same button for the same thing, so a change on screen never takes one from under a finger.</summary>
        sealed class Cells
        {
            public struct Cell { public string Key, Name, Detail, Cost, Blocked, Tip; public bool Deadly; public System.Action Act; }

            readonly HudController hud; readonly VisualElement into; readonly string style; readonly bool detailed; readonly VisualElement before;
            readonly Dictionary<string, Button> made = new Dictionary<string, Button>(); List<Cell> cells = new List<Cell>();

            public Cells(HudController hud, VisualElement into, string style, bool detailed, VisualElement before = null)
            { this.hud = hud; this.into = into; this.style = style; this.detailed = detailed; this.before = before; }

            public int Count => cells.Count;
            public IEnumerable<string> Keys => cells.Select(c => c.Key);
            public Button this[string key] => made.TryGetValue(key, out var b) ? b : null;
            public bool Press(int i) { if (i < 0 || i >= cells.Count) return false; cells[i].Act(); return true; }
            public bool Press(string key) => Press(cells.FindIndex(c => c.Key == key));

            Button Make(string key)
            {
                var b = new Button { name = key == "" ? null : NameOf(key) }; b.AddToClassList(style); hud.Ready(b);
                b.clicked += () => { if (hud.tookHold != b) Press(key); };
                if (!detailed) return b;
                Label Add(VisualElement to, string name, string look) { var l = new Label { name = name, pickingMode = PickingMode.Ignore }; l.AddToClassList(look); to.Add(l); return l; }
                if (style == "module")
                {
                    var head = new VisualElement { pickingMode = PickingMode.Ignore }; head.AddToClassList("module-head"); b.Add(head);
                    Add(head, "label", "module-name"); Add(head, "cost", "module-cost"); Add(b, "detail", "module-text");
                }
                else { Add(b, "label", style + "-label"); Add(b, "detail", style + "-detail"); }
                if (style == "choice") { var go = new VisualElement { pickingMode = PickingMode.Ignore }; go.AddToClassList("go"); b.Add(go); }
                return b;
            }
            string NameOf(string key) => style == "contact" ? "contact-" + key : style == "choice" ? "choice-" + key : key;

            public void Set(List<Cell> next)
            {
                foreach (var gone in made.Keys.Where(k => next.All(c => c.Key != k)).ToList()) { hud.tips.Remove(made[gone]); made[gone].RemoveFromHierarchy(); made.Remove(gone); }
                cells = next;
                for (int i = 0; i < next.Count; i++)
                {
                    var c = next[i];
                    if (!made.TryGetValue(c.Key, out var b)) { made[c.Key] = b = Make(c.Key); if (before != null) into.Insert(into.IndexOf(before), b); else into.Add(b); }
                    if (i > 0 && b.parent.IndexOf(b) < b.parent.IndexOf(made[next[i - 1].Key])) b.PlaceInFront(made[next[i - 1].Key]);
                    string about = c.Deadly && c.Blocked == null ? "This loses the ship. " + c.Detail : c.Detail ?? "";
                    if (detailed)
                    {
                        b.Q<Label>("label").text = c.Name; var d = b.Q<Label>("detail"); d.text = c.Blocked ?? about; Show(d, d.text != "");
                        if (b.Q<Label>("cost") is { } cost) cost.text = c.Cost;
                    }
                    else b.text = c.Name + (c.Deadly && c.Blocked == null ? "\n<size=12>Loses the ship</size>" : string.IsNullOrEmpty(c.Detail) ? "" : $"\n<size=12>{c.Detail}</size>");
                    b.EnableInClassList("deadly", c.Deadly && c.Blocked == null);
                    hud.State(b, c.Blocked, c.Tip ?? c.Detail ?? "");
                }
            }
        }

        void HideTip() => tooltip.style.display = DisplayStyle.None;

        /// <summary>Says what a button does. False if there is nothing to add to the words on it.</summary>
        bool ShowTip(Button b)
        {
            if (!tips.TryGetValue(b, out var text)) return false;
            tooltipText.text = text;
            tooltip.style.display = string.IsNullOrEmpty(text) || b.text.StartsWith(text) || text == "The " + b.text.Split('\n')[0] ? DisplayStyle.None : DisplayStyle.Flex;
            var at = safe.WorldToLocal(b.worldBound);
            tooltip.style.left = Mathf.Clamp(at.center.x - 130, 8, Mathf.Max(8, safe.layout.width - 268));
            // Over the whole panel, never across its words.
            float over = sheet.Contains(b) ? safe.WorldToLocal(sheet.worldBound).yMin : at.yMin;
            if (SubtitleVisible) over = Mathf.Min(over, safe.WorldToLocal(subtitle.worldBound).yMin);     // nor across somebody speaking
            if (over < 60f) { tooltip.style.bottom = StyleKeyword.Auto; tooltip.style.top = at.yMax + 6; }
            else { tooltip.style.top = StyleKeyword.Auto; tooltip.style.bottom = safe.layout.height - over + 8; }
            return tooltip.style.display == DisplayStyle.Flex;
        }

        /// <summary>The height everything was drawn to fit, clear of notch and home bar.</summary>
        const float ShortestPanel = 740f;

        void ApplySafeArea()
        {
            var area = SafeAreaOverride ?? Screen.safeArea; var screen = new Vector2Int(Screen.width, Screen.height);
            if (area == lastSafe && screen == lastScreen || root.panel == null) return;
            lastSafe = area; lastScreen = screen;
            // A short phone gets the same panel a little smaller, so that no order is ever off the screen.
            float tall = area.height / screen.y * root.panel.visualTree.layout.height * doc.panelSettings.scale;
            float fit = tall > 0f ? Mathf.Clamp(tall / (screen.y > screen.x ? ShortestPanel : 560f), .8f, 1f) : 1f;
            if (Mathf.Abs(fit - doc.panelSettings.scale) > .004f) { doc.panelSettings.scale = fit; lastScreen = default; return; }     // laid out again next frame
            var tl = RuntimePanelUtils.ScreenToPanel(root.panel, new Vector2(area.xMin, screen.y - area.yMax));
            var br = RuntimePanelUtils.ScreenToPanel(root.panel, new Vector2(screen.x - area.xMax, area.yMin));
            bool wide = screen.x > screen.y;
            BackAll(wide);
            root.EnableInClassList("wide", wide);
            root.EnableInClassList("low", wide && root.panel.visualTree.layout.height < 560f);      // a phone on its side
            // Panels run to the screen edge; only their contents keep clear of the notch and home indicator.
            safe.style.paddingLeft = tl.x; safe.style.paddingRight = br.x;
            top.style.paddingTop = 12 + tl.y;
            menuButton.style.top = 4 + tl.y; menuButton.style.right = 4 + br.x; // clear of the notch
            foot.style.paddingBottom = Mathf.Max(14f, br.y + 2f); // the subtitle needs this too, when it stands alone
            titles.style.paddingBottom = br.y; titles.style.paddingTop = tl.y;
            about.style.paddingTop = menu.style.paddingTop = help.style.paddingTop = tl.y;
            foreach (var layer in new[] { card, end, about, menu, help })
            {
                layer.style.paddingLeft = tl.x; layer.style.paddingRight = br.x;
                layer.Q<VisualElement>(className: "card").style.paddingBottom = 16 + br.y;
            }
        }

        /// <summary>The middle of the scene that no panel covers, as a share of the screen height from the top.</summary>
        public float FreeCentre
        {
            get
            {
                float all = safe == null ? 0f : safe.layout.height;
                if (!(all > 0f)) return .45f;
                var over = endOpen != Outcome.None ? end : CardVisible ? card : null;
                float below = over != null ? over.Q<VisualElement>(className: "card").layout.height : foot.layout.height;
                float above = top.resolvedStyle.display == DisplayStyle.None ? 0f : top.layout.height - top.resolvedStyle.paddingBottom * .6f;
                float centre = (above + all - below) * .5f / all;
                return float.IsNaN(centre) ? .45f : Mathf.Clamp(centre, .2f, .5f);
            }
        }

        /// <summary>The part of the screen no panel covers, as shares of its height from the top: where it begins and where it ends.</summary>
        public Vector2 FreeSpan
        {
            get
            {
                float all = safe == null ? 0f : safe.layout.height;
                if (!(all > 0f)) return new Vector2(0f, 1f);
                var over = endOpen != Outcome.None ? end : CardVisible ? card : null;
                float below = over != null ? over.Q<VisualElement>(className: "card").layout.height - 40f : foot.resolvedStyle.display == DisplayStyle.None ? 0f : foot.layout.height - 34f;
                float above = backedWide == true || top.resolvedStyle.display == DisplayStyle.None ? 0f : top.layout.height - top.resolvedStyle.paddingBottom;
                var span = new Vector2(above / all, 1f - below / all);
                return float.IsNaN(span.x + span.y) || span.y - span.x < .12f ? new Vector2(0f, 1f) : span;
            }
        }

        int uiPressed = -9;

        /// <summary>
        /// Also true just after a button was pressed: when a frame runs long, the press can reach the camera only after the panel
        /// has moved from under it, and it must not then count as a press on the scene behind.
        /// </summary>
        public bool IsPointerOverUI(Vector2 screen)
        {
            if (Time.frameCount - uiPressed <= 3) return true;
            if (root?.panel == null) return false;
            var at = RuntimePanelUtils.ScreenToPanel(root.panel, new Vector2(screen.x, Screen.height - screen.y));
            return root.panel.Pick(at) != null;
        }
    }
}
