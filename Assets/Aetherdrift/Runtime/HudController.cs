using System.Collections.Generic;
using System.Linq;
using Aetherdrift.Core;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace Aetherdrift
{
    /// <summary>Bottom sheet, transmissions and shortcuts. Reads the simulation; never changes rules.</summary>
    [RequireComponent(typeof(UIDocument))]
    public sealed class HudController : MonoBehaviour
    {
        VisualElement root, safe, sheet, card, choices, end, tooltip, cardLines, endLines, subtitle;
        Label turn, orders, isotopes, alloy, signature, camo, sweep, log, nodeName, nodeInfo, hint, cardTitle, cardNote, endTitle, endBody, endNote, tooltipText, subtitleSpeaker, subtitleText;
        Button scan, harvest, trade, endTurn, drift, post, refit, mute, quiet, hot;
        VisualElement harvestRow, actionRow, contacts, refitList, head, top, foot;
        readonly Dictionary<Button, string> tips = new Dictionary<Button, string>();
        readonly Queue<string> lines = new Queue<string>();
        bool harvestOpen, refitOpen, held;

        /// <summary>Real time, because recordings play in real time. The frame clock falls behind when the window is hidden.</summary>
        static float Clock => Time.realtimeSinceStartup;

        // Speech. Short lines queue as subtitles; a card's own lines are read out in order.
        const float LongestWait = 20f; // a safety net; the line itself is what a card waits for
        readonly Queue<LineDef> subtitles = new Queue<LineDef>(), reading = new Queue<LineDef>();
        float voiceEnds, subtitleUntil, readAt, cardDue;
        /// <summary>How long the card has been up. A slow frame counts as a short one: the player saw it only once.</summary>
        float cardSeen;
        LineDef speaking;
        string cardFor = "", cardOpen = "";
        Outcome endOpen;

        /// <summary>True once a card is on screen, which can be a moment after the event was raised.</summary>
        public bool CardVisible => cardOpen != "";
        public bool SubtitleVisible => subtitle.style.display == DisplayStyle.Flex;
        /// <summary>Stands in for a notch and home indicator in scripted checks.</summary>
        public static Rect? SafeAreaOverride;
        Rect lastSafe;
        Vector2Int lastScreen;

        GameRoot Root => GameRoot.Instance;
        GameStateManager Game => Root.Game;
        string Selected => Root.SelectedNodeId;

        void OnEnable()
        {
            var doc = GetComponent<UIDocument>();
            // A cursor needs less room than a thumb.
            if (!Application.isEditor && !Application.isMobilePlatform) doc.panelSettings.referenceDpi = 215;
            root = doc.rootVisualElement;
            T Q<T>(string n) where T : VisualElement => root.Q<T>(n);
            safe = Q<VisualElement>("safe"); sheet = Q<VisualElement>("sheet");
            card = Q<VisualElement>("card-layer"); choices = Q<VisualElement>("choices"); end = Q<VisualElement>("end-layer");
            tooltip = Q<VisualElement>("tooltip"); tooltipText = Q<Label>("tooltip-text");
            turn = Q<Label>("turn"); isotopes = Q<Label>("isotopes"); alloy = Q<Label>("alloy"); signature = Q<Label>("signature");
            camo = Q<Label>("camo"); sweep = Q<Label>("sweep"); log = Q<Label>("log");
            nodeName = Q<Label>("node-name"); nodeInfo = Q<Label>("node-info"); hint = Q<Label>("hint");
            cardTitle = Q<Label>("card-title"); cardNote = Q<Label>("card-note"); cardLines = Q<VisualElement>("card-lines"); endLines = Q<VisualElement>("end-lines"); endNote = Q<Label>("end-note");
            orders = Q<Label>("orders"); subtitle = Q<VisualElement>("subtitle"); subtitleSpeaker = Q<Label>("subtitle-speaker"); subtitleText = Q<Label>("subtitle-text");
            endTitle = Q<Label>("end-title"); endBody = Q<Label>("end-body");
            harvestRow = Q<VisualElement>("harvest-row"); contacts = Q<VisualElement>("contacts"); actionRow = Q<VisualElement>("action-row"); head = Q<VisualElement>("sheet-head"); top = Q<VisualElement>("top"); foot = Q<VisualElement>("foot"); refitList = Q<VisualElement>("refit-list");
            scan = Bind("scan", DoScan); harvest = Bind("harvest", ToggleHarvest); trade = Bind("trade", DoTrade);
            endTurn = Bind("end-turn", DoEndTurn); drift = Bind("drift", DoDrift); post = Bind("post", DoPost); refit = Bind("refit", ToggleRefit); mute = Bind("mute", ToggleMute);
            mute.generateVisualContent += DrawSpeaker;
            Bind("back", () => { harvestOpen = false; AudioDirector.Sfx("ui_tap"); Refresh(); });
            quiet = Bind("quiet", () => DoHarvest(HarvestMode.Quiet)); hot = Bind("hot", () => DoHarvest(HarvestMode.Hot));
            foreach (var e in new[] { sheet, subtitle, card.Q<VisualElement>(className: "card"), end.Q<VisualElement>(className: "card"), refitList }) e.AddToClassList("fade");
            foreach (var e in new VisualElement[] { harvestRow, actionRow, sweep, log, nodeInfo }) { e.AddToClassList("fade"); e.AddToClassList("still"); }
            root.Query(className: "fade").ForEach(e => Show(e, e.ClassListContains("card"))); // nothing is up until Refresh says so
            counters = new[] { new Counter(signature), new Counter(camo, "%"), new Counter(isotopes), new Counter(alloy) };
            Bind("restart", () => { AudioDirector.Sfx("ui_tap"); Root.Restart(); });
        }

        // ---- Soft backings ------------------------------------------------

        const int Feather = 64;
        readonly List<Texture2D> backings = new List<Texture2D>();
        bool? backedWide;

        /// <summary>Darkness that fades out towards the open sides, sliced so the fade keeps its width at any size.</summary>
        void Back(VisualElement e, float strength, bool left, bool right, bool up, bool down)
        {
            const int size = Feather * 2 + 4;
            var t = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave };
            float Edge(int at, bool open) => open ? Mathf.SmoothStep(0f, 1f, at / (float)Feather) : 1f;
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                    t.SetPixel(x, y, new Color(.008f, .02f, .024f, strength * Edge(x, left) * Edge(size - 1 - x, right) * Edge(size - 1 - y, up) * Edge(y, down)));
            t.Apply(false, true); backings.Add(t);
            e.style.backgroundImage = new StyleBackground(t);
            e.style.unitySliceLeft = e.style.unitySliceRight = e.style.unitySliceTop = e.style.unitySliceBottom = Feather;
        }

        void BackAll(bool wide)
        {
            if (backedWide == wide) return;
            backedWide = wide;
            foreach (var t in backings) Destroy(t);
            backings.Clear();
            Back(top, wide ? .42f : .80f, false, wide, false, true);     // light: the star shines through it on a wide screen
            Back(foot, .88f, wide, wide, true, false);
            foreach (var layer in new[] { card, end }) Back(layer.Q<VisualElement>(className: "card"), .94f, wide, wide, true, false);
        }

        /// <summary>A small speaker in the corner: waves when on, struck through when off.</summary>
        static void DrawSpeaker(MeshGenerationContext c)
        {
            var p = c.painter2D; var o = c.visualElement.contentRect.center;
            Vector2 At(float x, float y) => o + new Vector2(x, y);
            p.fillColor = p.strokeColor = new Color(.86f, .90f, .87f); p.lineWidth = 1.5f; p.lineCap = LineCap.Round;
            p.BeginPath(); p.MoveTo(At(-9, -3)); p.LineTo(At(-5, -3)); p.LineTo(At(0, -7)); p.LineTo(At(0, 7)); p.LineTo(At(-5, 3)); p.LineTo(At(-9, 3)); p.ClosePath(); p.Fill();
            if (AudioDirector.Muted) { p.BeginPath(); p.MoveTo(At(4, -4)); p.LineTo(At(11, 4)); p.MoveTo(At(11, -4)); p.LineTo(At(4, 4)); p.Stroke(); return; }
            p.BeginPath(); p.Arc(At(0, 0), 5f, -45f, 45f); p.Stroke();
            p.BeginPath(); p.Arc(At(0, 0), 9.5f, -45f, 45f); p.Stroke();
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
            b.clicked += action;
            b.focusable = false; // Space must always mean End Turn, not "press the last button".
            b.RegisterCallback<PointerEnterEvent>(e => ShowTip(b, e.pointerType));
            b.RegisterCallback<PointerLeaveEvent>(_ => tooltip.style.display = DisplayStyle.None);
            return b;
        }

        void Start()
        {
            Root.Changed += Refresh;
            Root.Started += OnStarted;
            Root.Logged += OnLogged;
            Root.Spoke += OnSpoke;
            Root.Picked += OnPicked;
            // Every contact stays reachable even when it is outside the frame.
            foreach (var n in Game.Nodes)
            {
                string id = n.Id;
                var b = new Button(() => Root.Select(Selected == id ? null : id)) { text = string.IsNullOrEmpty(n.ShortName) ? n.DisplayName : n.ShortName, focusable = false, name = "contact-" + id };
                b.AddToClassList("contact");
                contacts.Add(b);
            }
            foreach (var m in Game.Refits) refitList.Add(ModuleButton(m));
            Refresh();
        }

        void OnDestroy()
        {
            foreach (var t in backings) Destroy(t);
            if (Root == null) return;
            Root.Changed -= Refresh; Root.Started -= OnStarted; Root.Logged -= OnLogged; Root.Spoke -= OnSpoke; Root.Picked -= OnPicked;
        }

        Button ModuleButton(ShipModuleDef m)
        {
            string id = m.Id;
            var b = new Button(() => Try(Game.WhyNotRefit(id), () => Game.Refit(id), "refit")) { focusable = false, name = "refit-" + id };
            b.AddToClassList("module");
            var head = new VisualElement { pickingMode = PickingMode.Ignore }; head.AddToClassList("module-head");
            Label Add(VisualElement to, string text, string style) { var l = new Label(text) { pickingMode = PickingMode.Ignore }; l.AddToClassList(style); to.Add(l); return l; }
            Add(head, m.DisplayName, "module-name"); Add(head, "", "module-cost").name = "cost";
            b.Add(head);
            Add(b, m.Benefit + " " + m.Drawback, "module-text");
            return b;
        }

        void OnStarted()
        {
            harvestOpen = refitOpen = false; lines.Clear(); subtitles.Clear(); reading.Clear(); whyNot = ""; snapNumbers = true;
            subtitleUntil = readAt = 0; speaking = null; cardFor = cardOpen = ""; endOpen = Outcome.Playing;
            subtitle.style.display = DisplayStyle.None;
            AudioDirector.StopVoice();
        }

        void OnPicked(string id) { harvestOpen = refitOpen = false; whyNot = ""; AudioDirector.Sfx("ui_select"); }

        void OnLogged(string line)
        {
            if (lines.Count == 0 || lines.Last() != line) lines.Enqueue(line);
            logUntil = Clock + 7f;
            while (lines.Count > 2) lines.Dequeue();
        }

        /// <summary>Every player action ends here, so each one makes exactly one sound.</summary>
        void Try(string why, System.Func<bool> act, string sfx)
        {
            whyNot = "";
            if (why == null && act()) { AudioDirector.Sfx(sfx); return; }
            Refuse(why);
        }

        /// <summary>A finger cannot hover, so a refused press says why, in words, where the player is looking.</summary>
        void Refuse(string why)
        {
            AudioDirector.Sfx("ui_blocked");
            whyNot = why ?? ""; whyUntil = Clock + 3f;
            Refresh();
        }

        string whyNot = "";
        float whyUntil, logUntil;

        void DoScan() => Try(Game.WhyNotScan(Selected), () => Game.Scan(Selected), "scan_ping");
        void DoTrade() => Try(Game.WhyNotTrade(Selected), () => Game.Trade(Selected), "trade");
        void DoDrift() => Try(Game.WhyNotDrift(Selected), () => Game.Drift(Selected), "drift");
        void DoPost() => Try(Game.WhyNotDeployPost(Selected), () => Game.DeployPost(Selected), "post_deploy");
        void DoEndTurn() { harvestOpen = refitOpen = false; Try(Game.WhyNotEndTurn(), () => Game.EndTurn(), "turn_end"); }
        void DoHarvest(HarvestMode mode) { harvestOpen = false; Try(Game.WhyNotHarvest(Selected), () => Game.Harvest(Selected, mode), mode == HarvestMode.Hot ? "harvest_hot" : "harvest_quiet"); }

        void ToggleHarvest()
        {
            string why = Game.WhyNotHarvest(Selected);
            if (why != null) { Refuse(why); return; }
            whyNot = ""; AudioDirector.Sfx("ui_tap");
            harvestOpen = !harvestOpen; Refresh();
        }

        void ToggleRefit() { if (Selected != "") Root.Select(null); refitOpen = !refitOpen; whyNot = ""; AudioDirector.Sfx("ui_tap"); Refresh(); }
        void ToggleMute() { AudioDirector.Muted = !AudioDirector.Muted; AudioDirector.Sfx("ui_tap"); Refresh(); }

        void DoChoose(int index)
        {
            var e = Game.PendingEvent;
            if (e == null || index >= e.Choices.Count) return;
            // The second half of an impatient double tap must not decide anything.
            if (cardSeen < .4f) return;
            var choice = e.Choices[index];
            bool can = Game.WhyNotChoose(index) == null;
            // The card's voice stops when it is answered, before anyone replies.
            if (can) { reading.Clear(); speaking = null; AudioDirector.StopVoice(); }
            Try(Game.WhyNotChoose(index), () => Game.Choose(index), string.IsNullOrEmpty(choice.Sfx) ? "ui_tap" : choice.Sfx);
        }

        void Update()
        {
            if (Game == null) return;
            if (held != GameRoot.Hold) { held = GameRoot.Hold; safe.style.display = held ? DisplayStyle.None : DisplayStyle.Flex; }
            if (held) return;
            ApplySafeArea();
            foreach (var c in counters) c.Tick();
            if (CardVisible) cardSeen += Mathf.Min(Time.unscaledDeltaTime, 1f / 30f);
            if (whyNot != "" && Clock > whyUntil) { whyNot = ""; Refresh(); }
            if (lines.Count > 0 && Clock > logUntil) { lines.Clear(); Refresh(); }
            Speak();
            // One voice at a time: the written order waits while somebody is talking.
            orders.EnableInClassList("hushed", SubtitleVisible);
            // A card may use the room under the readings, and no more, so it can never cover them.
            float clear = top.layout.height - 30f;
            if (clear > 0f && !Mathf.Approximately(clear, cardClear)) { cardClear = clear; card.style.paddingTop = end.style.paddingTop = clear; }
            var k = Keyboard.current;
            if (k == null) return;
            if (k.mKey.wasPressedThisFrame) ToggleMute();
            if (Game.State.Outcome != Outcome.Playing) return;
            int digit = k.digit1Key.wasPressedThisFrame ? 0 : k.digit2Key.wasPressedThisFrame ? 1 : k.digit3Key.wasPressedThisFrame ? 2 : k.digit4Key.wasPressedThisFrame ? 3 : -1;
            if (Game.PendingEvent != null)
            {
                if (!CardVisible) { if (digit >= 0 || k.spaceKey.wasPressedThisFrame) cardDue = 0; }
                else if (digit >= 0) DoChoose(digit);
                return;
            }
            if (harvestOpen)
            {
                if (digit == 0) { DoHarvest(HarvestMode.Quiet); return; }
                if (digit == 1) { DoHarvest(HarvestMode.Hot); return; }
            }
            if (k.escapeKey.wasPressedThisFrame && (harvestOpen || refitOpen)) { harvestOpen = refitOpen = false; Refresh(); return; }
            if (digit == 0) DoScan();
            else if (digit == 1) ToggleHarvest();
            else if (digit == 2) DoTrade();
            else if (digit == 3 || k.spaceKey.wasPressedThisFrame) DoEndTurn();
            else if (k.dKey.wasPressedThisFrame) DoDrift();
            else if (k.lKey.wasPressedThisFrame) DoPost();
            else if (k.rKey.wasPressedThisFrame) ToggleRefit();
            else if (k.tabKey.wasPressedThisFrame) SelectNext();
        }

        // ---- Speech --------------------------------------------------------

        void OnSpoke(LineDef line) => subtitles.Enqueue(line);

        /// <summary>Long enough for the recording, or to read it if there is none.</summary>
        float Say(LineDef line)
        {
            float recorded = AudioDirector.Voice(line.VoiceId), reading = 1.4f + line.Text.Length * 0.052f;
            voiceEnds = Clock + (recorded > 0f ? recorded : reading);
            // Nobody speaks straight after the Marguerite stops.
            float beat = line.VoiceId == Script.MargueriteSilent.VoiceId ? 1.6f : 0.35f;
            return CardVisible && recorded > 0f ? recorded + beat : Mathf.Max(recorded, reading) + beat;
        }

        void Speak()
        {
            float now = Clock;
            CarryStatic(now);
            bool waiting = Game.PendingEvent != null && Game.State.Outcome == Outcome.Playing;
            if (CardVisible || endOpen != Outcome.Playing)
            {
                if (reading.Count > 0 && now >= readAt) { speaking = reading.Dequeue(); readAt = now + Say(speaking); }
                return;
            }
            if (now >= subtitleUntil)
            {
                bool next = subtitles.Count > 0;
                if (next)
                {
                    var line = subtitles.Dequeue();
                    speaking = line; subtitleText.text = line.Text;
                    subtitleUntil = now + Say(line);
                }
                Reveal(subtitle, next);
            }
            // Say so when a card is waiting for the line, since a press skips to it.
            if (SubtitleVisible) subtitleSpeaker.text = waiting ? speaking.Speaker + "  <color=#A6B6AC>Tap to go on</color>" : speaking.Speaker;
            bool skip = waiting && (Pointer.current?.press.wasPressedThisFrame ?? false);
            if (waiting && (skip || now >= cardDue || !SubtitleVisible)) OpenCard();
        }

        bool staticOn;

        /// <summary>Radio static under every word the Marguerite sends. When she stops in the middle of one, it stops with her.</summary>
        void CarryStatic(float now)
        {
            bool on = speaking != null && speaking.Speaker == Script.MargueriteCall.Speaker && now < voiceEnds;
            if (on == staticOn) return;
            staticOn = on;
            AudioDirector.Loop("radio_static", on ? 0.4f : 0f);
            // Loop fades. Her last transmission must not: stop the source outright.
            if (!on && speaking?.VoiceId == Script.MargueriteSilent.VoiceId)
                foreach (var source in FindObjectsByType<AudioSource>())
                    if (source.clip != null && source.clip.name == "radio_static") source.Stop();
        }

        void ReadOut(VisualElement into, IEnumerable<LineDef> spoken)
        {
            subtitles.Clear(); subtitleUntil = 0; speaking = null; subtitle.style.display = DisplayStyle.None;
            AudioDirector.StopVoice();
            into.Clear(); reading.Clear(); readAt = Clock + 0.25f;
            foreach (var line in spoken)
            {
                string role = Script.Role(line.Speaker);
                var who = new Label($"<color=#FFC470>{line.Speaker}</color>  {role}"); who.AddToClassList("speaker"); into.Add(who);
                var words = new Label(line.Text); words.AddToClassList("speech"); into.Add(words);
                reading.Enqueue(line);
            }
        }

        void OpenCard()
        {
            var e = Game.PendingEvent;
            cardOpen = e.Id; cardSeen = 0f;
            AudioDirector.Sfx("card_open");
            cardTitle.text = e.Title;
            ReadOut(cardLines, e.Lines);
            cardNote.text = e.Note; cardNote.style.display = string.IsNullOrEmpty(e.Note) ? DisplayStyle.None : DisplayStyle.Flex;
            Refresh();
        }

        void SelectNext()
        {
            int at = -1;
            for (int i = 0; i < Game.Nodes.Count; i++) if (Game.Nodes[i].Id == Selected) at = i;
            do at = (at + 1) % Game.Nodes.Count; while (!Game.IsPresent(Game.Nodes[at].Id));
            Root.Select(Game.Nodes[at].Id);
        }

        void Refresh()
        {
            if (Game == null) return;
            var s = Game.State; var b = Game.Balance;
            turn.text = s.Turn.ToString(); root.Q<Label>("turn-key").text = $"Turn / {b.TurnsToSurvive}";
            counters[0].Set(Mathf.RoundToInt(s.Signature), snapNumbers); counters[1].Set(Mathf.RoundToInt(Game.Camouflage * 100f), snapNumbers);
            counters[2].Set(s.Isotopes, snapNumbers); counters[3].Set(s.Alloy, snapNumbers); snapNumbers = false;
            signature.EnableInClassList("loud", s.Signature >= 65f);
            orders.text = $"<color=#FFC470>Roe</color>  {Game.Orders}";
            Show(orders, Game.Orders != "" && Game.PendingEvent == null && !(refitOpen && Selected == ""));
            mute.MarkDirtyRepaint();
            int eta = Game.SweepEta, ping = Mathf.RoundToInt(Game.PingForecast);
            Reveal(sweep, eta >= 0 && s.Outcome == Outcome.Playing);
            sweep.text = eta == 0 ? "Sweep. Noise carries further this turn."
                : (eta == 1 ? "Sweep next turn. " : "Sweep in two turns. ") + (ping > 0 ? $"At least +{ping} signature." : "Your decoy will draw it.");
            sweep.EnableInClassList("active", s.Sweep == SweepPhase.Active);
            log.text = string.Join("\n", lines);

            foreach (var c in contacts.Children())
            {
                string id = c.name.Substring("contact-".Length);
                c.EnableInClassList("selected", id == Selected);
                c.style.display = Game.IsPresent(id) ? DisplayStyle.Flex : DisplayStyle.None;
            }
            var node = Game.Node(Selected);
            if (node == null)
            {
                nodeName.text = refitOpen ? "Refit the Vesper" : string.IsNullOrEmpty(s.LocationId) ? "Choose a contact." : $"At the {Game.Node(s.LocationId).ShortName}. Choose a contact.";
                nodeInfo.text = "";
            }
            else
            {
                nodeName.text = node.DisplayName;
                var ns = Game.NodeStateOf(node.Id);
                string left = ns.Scanned && node.Reserves > 0 ? $" {ns.Remaining} alloy left." : "";
                string cover = node.Type != SectorType.Lifeboat && s.LocationId != node.Id ? $" {Mathf.RoundToInt(node.CamouflageBonus * 100)}% cover." : "";
                string offer = ns.Scanned && node.Type != SectorType.Lifeboat && s.LocationId == node.Id && !Game.Nodes.Any(n => Game.HasPost(n.Id)) ? " A listening post here would hear sweeps a turn sooner." : "";
                string listening = Game.HasPost(node.Id) ? " Your post is listening." : "";
                string about = node.Type == SectorType.Lifeboat && !Game.HasFlag(Flags.Answered) && Game.PendingEvent == null ? "Still calling, in the clear. Louder than before." : node.Description;
                string yields = node.Id == s.LocationId && ns.Scanned && (node.Type == SectorType.Derelict || node.Type == SectorType.NebulaPocket) ? $" Anchored here: +{b.AnchoredYieldBonus} a harvest." : "";
                nodeInfo.text = $"{about}{left}{cover}{yields}{listening}{offer}";
            }
            if (whyNot != "") nodeInfo.text = whyNot;
            nodeInfo.EnableInClassList("why", whyNot != "");
            nodeName.EnableInClassList("prompt", node == null && !refitOpen);
            hint.text = s.ActionsLeft == 0 ? "No actions left" : s.ActionsLeft == 1 ? "1 action left" : $"{s.ActionsLeft} actions left";

            // Only what could be done here and now gets a button. The rest would be dead weight on a small screen.
            bool acts = node != null && s.ActionsLeft > 0, place = acts && node.Type != SectorType.Lifeboat, known = place && Game.NodeStateOf(node.Id).Scanned;
            bool gathers = known && node.IsotopeYield + node.AlloyYield > 0 && (node.Reserves <= 0 || Game.NodeStateOf(node.Id).Remaining > 0);
            Show(scan, place && !known); Show(harvest, gathers);
            Show(trade, place && node.Id == Game.Enclave.NodeId && Game.HasFlag(Flags.GuildContact) && s.Trust >= Game.Enclave.BetrayalRiskThreshold);
            Show(drift, place && s.LocationId != node.Id); Show(post, place && !Game.HasPost(node.Id));
            drift.text = Costs("Drift", Isotopes(Game.DriftCost)); post.text = Costs("Listen", $"{b.PostAlloyCost} alloy");
            State(drift, Game.WhyNotDrift(Selected), $"{Game.DriftCost} isotopes, {Noise(b.DriftNoise)}.");
            State(post, Game.WhyNotDeployPost(Selected), "Warns of a sweep one turn sooner. Dulls the ping while you anchor beside it. A little louder every turn.");
            Show(refit, node == null && (refitOpen || Game.Refits.Any(m => Game.WhyNotRefit(m.Id) == null))); Reveal(refitList, node == null && refitOpen);
            // The open list needs the room on a phone.
            // With the list open a refusal takes the place of the action count, so nothing moves under the finger.
            bool listed = refitOpen && node == null;
            if (listed && whyNot != "") hint.text = whyNot;
            Reveal(nodeInfo, node != null || whyNot != "" && !listed); Show(contacts, !refitOpen || node != null);
            refit.text = refitOpen ? "Close" : Costs("Refit", "alloy only");
            State(refit, null, "Fit a module. Costs alloy, not an action.");
            foreach (var m in Game.Refits)
            {
                var row = refitList.Q<Button>("refit-" + m.Id); string why = Game.WhyNotRefit(m.Id); bool fitted = Game.IsInstalled(m.Id);
                row.Q<Label>("cost").text = fitted ? "Fitted" : $"{m.AlloyCost} alloy";
                row.EnableInClassList("fitted", fitted); row.EnableInClassList("blocked", why != null && !fitted);
            }
            scan.text = Costs("Scan", Isotopes(b.ScanIsotopeCost)); harvest.text = Costs("Harvest", "quiet or hot"); trade.text = Costs("Trade", $"{Game.TradeCost} alloy");
            State(mute, null, "Subtitles are always shown.");
            State(scan, Game.WhyNotScan(Selected), $"Send a stealth drone. {b.ScanIsotopeCost} isotope, {Noise(b.ScanNoise)}.");
            string noHarvest = Game.WhyNotHarvest(Selected);
            if (noHarvest != null) harvestOpen = false;
            State(harvest, noHarvest, "Run the refineries quiet or hot.");
            State(trade, Game.WhyNotTrade(Selected), $"{Game.TradeCost} alloy for {Game.Enclave.TradeIsotopes} isotopes, {Noise(b.TradeNoise)}.");
            State(endTurn, Game.WhyNotEndTurn(), $"Burns {Game.Upkeep} {(Game.Upkeep == 1 ? "isotope" : "isotopes")}. Each action you do not use cools the hull by {Mathf.RoundToInt(b.RestDecay)}.");
            int change = Mathf.RoundToInt(Game.EndTurnForecast);
            endTurn.text = Costs("End Turn", "signature " + (change < 0 ? $"−{-change}" : $"+{change}"));
            Reveal(harvestRow, harvestOpen); Reveal(actionRow, !harvestOpen);
            if (harvestOpen)
            {
                quiet.text = Costs($"Quiet, +{Game.HarvestAmount(Selected, HarvestMode.Quiet)}", Noise(b.QuietNoise));
                hot.text = Costs($"Hot, +{Game.HarvestAmount(Selected, HarvestMode.Hot)}", Noise(b.HotNoise));
            }
            RefreshCard();
            Reveal(log, lines.Count > 0 && s.Outcome == Outcome.Playing && Game.PendingEvent == null && (!refitOpen || node != null));
            RefreshEnd();
        }

        static void Show(VisualElement e, bool on) => e.style.display = on ? DisplayStyle.Flex : DisplayStyle.None;

        static string Isotopes(int n) => n == 1 ? "1 isotope" : n + " isotopes";
        static string Costs(string name, string cost) => $"{name}\n<size=12>{cost}</size>";
        string Noise(float raw) => $"signature +{Mathf.RoundToInt(Game.Forecast(raw))}";

        void State(Button b, string blocked, string tip)
        {
            // Kept hoverable while unavailable so the tooltip can explain why.
            b.EnableInClassList("blocked", blocked != null);
            tips[b] = blocked ?? tip;
        }

        void RefreshCard()
        {
            var e = Game.State.Outcome == Outcome.Playing ? Game.PendingEvent : null;
            string due = e?.Id ?? "";
            if (due != cardFor) { cardFor = due; cardOpen = ""; cardDue = Clock + LongestWait; }
            Reveal(card, CardVisible);
            // While a card is on its way the sheet is gone too: nothing on it could be used.
            Reveal(sheet, e == null && Game.State.Outcome == Outcome.Playing);
            choices.Clear();
            if (!CardVisible) return;
            for (int i = 0; i < e.Choices.Count; i++)
            {
                int index = i; string blocked = Game.WhyNotChoose(i);
                var b = new Button(() => DoChoose(index)) { focusable = false, name = "choice-" + i };
                b.AddToClassList("choice");
                var label = new Label(e.Choices[i].Label); label.AddToClassList("choice-label");
                b.Add(label);
                string about = blocked ?? Game.Describe(e.Choices[i]);
                if (about != "") { var detail = new Label(about); detail.AddToClassList("choice-detail"); b.Add(detail); }
                b.EnableInClassList("blocked", blocked != null);
                choices.Add(b);
            }
        }

        void RefreshEnd()
        {
            var o = Game.State.Outcome;
            Reveal(end, o != Outcome.Playing);
            if (o == endOpen) return;
            endOpen = o;
            if (o == Outcome.Playing) return;
            var g = Game.State;
            endTitle.text = o == Outcome.Extinguished ? "Extinguished" : o == Outcome.ReachedChapterTwo ? "The Amber Drift" : "Still Dark";
            ReadOut(endLines, Game.EndingLine != null ? new[] { Game.EndingLine } : new LineDef[0]);
            endBody.text = Game.EndingSummary; Show(endBody, Game.EndingSummary != "");
            endNote.text = o == Outcome.Extinguished ? $"Your signature reached 100 on turn {g.Turn}, with a probe in the Shallows."
                : o == Outcome.ReachedChapterTwo ? $"You left on turn {g.Turn} with {g.Isotopes} isotopes and {g.Alloy} alloy. Chapter 2 begins here."
                : "The Vesper is still in the Shallows, and still dark.";
        }

        void ShowTip(Button b, string pointerType)
        {
            if (pointerType != UnityEngine.UIElements.PointerType.mouse || !tips.TryGetValue(b, out var text)) return;
            tooltipText.text = text;
            tooltip.style.display = DisplayStyle.Flex;
            var at = safe.WorldToLocal(b.worldBound);
            tooltip.style.left = Mathf.Clamp(at.center.x - 130, 8, Mathf.Max(8, safe.layout.width - 268));
            tooltip.style.bottom = safe.layout.height - at.yMin + 8;
        }

        void ApplySafeArea()
        {
            var area = SafeAreaOverride ?? Screen.safeArea; var screen = new Vector2Int(Screen.width, Screen.height);
            if (area == lastSafe && screen == lastScreen || root.panel == null) return;
            lastSafe = area; lastScreen = screen;
            var tl = RuntimePanelUtils.ScreenToPanel(root.panel, new Vector2(area.xMin, screen.y - area.yMax));
            var br = RuntimePanelUtils.ScreenToPanel(root.panel, new Vector2(screen.x - area.xMax, area.yMin));
            bool wide = screen.x > screen.y;
            BackAll(wide);
            root.EnableInClassList("wide", wide);
            // Panels run to the screen edge; only their contents keep clear of the notch and home indicator.
            safe.style.paddingLeft = tl.x; safe.style.paddingRight = br.x;
            top.style.paddingTop = 12 + tl.y;
            mute.style.top = 4 + tl.y; mute.style.right = 4 + br.x; // clear of the notch
            foot.style.paddingBottom = Mathf.Max(14f, br.y + 2f); // the subtitle needs this too, when it stands alone
            foreach (var layer in new[] { card, end })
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
                var over = endOpen != Outcome.Playing ? end : CardVisible ? card : null;
                float below = over != null ? over.Q<VisualElement>(className: "card").layout.height : foot.layout.height;
                return Mathf.Clamp((top.layout.height + all - below) * .5f / all, .2f, .5f);
            }
        }

        public bool IsPointerOverUI(Vector2 screen)
        {
            if (root?.panel == null) return false;
            var at = RuntimePanelUtils.ScreenToPanel(root.panel, new Vector2(screen.x, Screen.height - screen.y));
            return root.panel.Pick(at) != null;
        }
    }
}
