using System.Collections.Generic;
using System.Linq;
using Aetherdrift.Core;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace Aetherdrift
{
    /// <summary>The menu over the game, how to play, and what each button means when a finger rests on it.</summary>
    public sealed partial class HudController
    {
        enum Page { None, Menu, Help }
        Page page;
        VisualElement menu, help;
        Button menuButton, menuSound;

        /// <summary>True while the menu or its help covers the game. Nothing below it goes on until it is put away.</summary>
        public bool MenuUp => page != Page.None;
        /// <summary>Not while an ending is on its way: that moment is not to be covered.</summary>
        bool MenuReady => Journey.Stage == Stage.Play && !Journey.Leaving && (Live || EndVisible);

        void BindMenu()
        {
            menu = root.Q<VisualElement>("menu-layer"); help = root.Q<VisualElement>("help-layer");
            menuButton = Bind("menu", () => Turn(Page.Menu)); menuButton.generateVisualContent += DrawMenu;
            Bind("menu-close", () => Turn(Page.None)); Bind("menu-help", () => Turn(Page.Help)); Bind("help-close", () => Turn(Page.Menu));
            menuSound = Bind("menu-sound", ToggleMute); Bind("menu-title", () => Leave(Journey.ToTitle));
        }

        void Turn(Page to)
        {
            if (to != Page.None && !MenuReady) return;
            AudioDirector.Sfx("ui_tap");
            // Whoever was cut off by the menu can be read once more.
            if (to == Page.None && SubtitleVisible) subtitleUntil = Mathf.Max(subtitleUntil, Clock + 2.5f);
            page = to;
            if (to == Page.Help) WriteHelp();
            Refresh();
        }

        /// <summary>One step back: out of help, out of the menu, out of an open list. With nothing to leave, the menu.</summary>
        void Escape()
        {
            if (page == Page.Help) Turn(Page.Menu);
            else if (page == Page.Menu) Turn(Page.None);
            else if (open != List.None && Live && Game.PendingEvent == null) CloseList();
            else Turn(Page.Menu);
        }

        void RefreshMenu()
        {
            if (Journey.Stage != Stage.Play) page = Page.None;
            Show(menuButton, MenuReady && !MenuUp);
            // Hidden, but still laid out: the view behind is framed by these, and must not move.
            foreach (var e in new[] { top, foot, card, end }) e.style.visibility = MenuUp ? Visibility.Hidden : Visibility.Visible;
            if (MenuUp)
            {
                root.Q<Label>("menu-where").text = $"Chapter {Number(Game.Chapter.Number)}, turn {Game.State.Turn} of {Game.Balance.TurnsToSurvive}";
                menuSound.text = AudioDirector.Muted ? "Sound is off" : "Sound is on";
            }
            Reveal(menu, page == Page.Menu); Reveal(help, page == Page.Help);
        }

        bool OnMenuButton(Vector2 screen) =>
            menuButton.style.display == DisplayStyle.Flex && menuButton.worldBound.Contains(RuntimePanelUtils.ScreenToPanel(root.panel, new Vector2(screen.x, Screen.height - screen.y)));

        static void DrawMenu(MeshGenerationContext c)
        {
            var p = c.painter2D; var o = c.visualElement.contentRect.center;
            p.strokeColor = new Color(.86f, .90f, .87f); p.lineWidth = 1.8f; p.lineCap = LineCap.Round;
            for (int y = -6; y <= 6; y += 6) { p.BeginPath(); p.MoveTo(o + new Vector2(-9, y)); p.LineTo(o + new Vector2(9, y)); p.Stroke(); }
        }

        // ---- What things mean ------------------------------------------------

        /// <summary>What each usual order is for. The costs stand beside it, and come from the rules.</summary>
        string Meaning(string id) => id switch
        {
            "scan" => "Find out what is there. A place must be scanned before you can harvest it.",
            "harvest" => "Take fuel or metal" + (Game.Balance.WorkWhereAnchored ? " from the place you lie beside" : "") + ". Quiet brings less and makes little noise. Hot brings more and is loud.",
            "quiet" => "Run the refineries low: less to take, and little noise.",
            "hot" => "Run the refineries hard: more to take, and loud.",
            "trade" => "Give alloy for isotopes. Far quieter than a hot harvest.",
            "drift" => "Move the ship there. Each place has its own cover, and cover hides part of every noise you make.",
            "post" => "Leave a listener behind. It warns of a sweep one turn sooner, and softens the sweep while you lie beside it. It adds a little noise every turn.",
            "refit" => "Fit a part to the ship for good. It costs alloy, not an action.",
            "end" => $"The ship burns fuel and her hull cools. Each action you did not use cools it by {Mathf.RoundToInt(Game.Balance.RestDecay)} more.",
            _ => ""
        };

        void WriteHelp()
        {
            var into = root.Q<ScrollView>("help-lines"); into.Clear(); into.scrollOffset = Vector2.zero;
            var b = Game.Balance; bool own = Game.Chapter.OwnOrdersOnly;
            void Add(string name, string text)
            {
                if (string.IsNullOrEmpty(text)) return;
                var n = new Label(name); n.AddToClassList("help-name"); into.Add(n);
                var t = new Label(text); t.AddToClassList("body"); into.Add(t);
            }
            Add("Now", Game.Orders);
            Add("A turn", $"You have {b.ActionsPerTurn} actions. " + (own ? "Give an order from the list, then end the turn." : "Choose a place, give an order there, then end the turn."));
            Add("Any button", Touching ? "Hold it to read what it does. Holding never gives the order." : "Rest the pointer on it to read what it does.");
            Add("Signature", Game.Finale is ApexChapter ? "How loud the ship is, from 0 to 100. In this chapter the Lantern charges only while it is at 100."
                : "How loud the ship is, from 0 to 100. Nearly everything you do adds to it. It falls at the end of each turn.");
            Add("Cover", "How much of your noise the place around you hides.");
            Add("How the ship is lost", Game.Finale switch
            {
                ApexChapter _ => "The Lantern goes out, or time runs out.",
                BrokerChapter m => $"Fewer than {Units(m.PeoplesNeeded, "people")} have joined when the sweep begins, too many points are left open, or your signature reaches 100 during the sweep.",
                JudasChapter _ => "Suspicion reaches 100, or time runs out.",
                GhostChapter _ => "Your signature is at 100 while a probe is here, or time runs out.",
                _ => "Your signature is at 100 while a sweep is on you. A sweep adds to it when it arrives, and makes your noise carry further. Be quiet and covered before it comes."
            });
            if (own) return;
            Add("Isotopes and alloy", $"Isotopes are fuel: the ship burns {Game.Upkeep} every turn, and grows louder without them. Alloy pays for parts and trade. After turn {b.TurnsToSurvive} at the latest she moves on with what she holds.");
            foreach (var (id, name) in new[] { ("scan", "Scan"), ("harvest", "Harvest"), ("drift", "Drift"), ("trade", "Trade"), ("post", "Listening post"), ("refit", "Refit"), ("end", "End turn") }) Add(name, Meaning(id));
        }

        // ---- A finger that rests on a button -----------------------------------

        const string HeldKey = "aetherdrift.held";
        const float HoldFor = .45f;
        /// <summary>Set once a hold has been answered with words, until the next press: letting go must not give the order as well.</summary>
        Button tookHold, holding; float heldFor; Vector2 heldAt;
        static bool? learnt;

        /// <summary>For scripted checks: as if nobody had ever held a button here.</summary>
        public static void ForgetHold() => learnt = false;

        static bool Touching => Application.isMobilePlatform || Touchscreen.current != null;
        bool TeachHold => Touching && Game.Chapter.Number == 1 && !(learnt ??= SaveStore.OnDisk && PlayerPrefs.GetInt(HeldKey, 0) != 0);

        void ReadyHold(Button b)
        {
            b.RegisterCallback<PointerDownEvent>(e =>
            {
                tookHold = null; holding = e.pointerType == UnityEngine.UIElements.PointerType.mouse ? null : b;
                heldFor = 0f; heldAt = e.position;
            }, TrickleDown.TrickleDown);
            b.RegisterCallback<PointerMoveEvent>(e => { if (holding == b && ((Vector2)e.position - heldAt).magnitude > 12f) holding = null; }, TrickleDown.TrickleDown);
            b.RegisterCallback<PointerUpEvent>(_ => holding = null, TrickleDown.TrickleDown);
            b.RegisterCallback<PointerCancelEvent>(_ => holding = null, TrickleDown.TrickleDown);
            b.RegisterCallback<PointerCaptureOutEvent>(_ => { if (holding == b) holding = null; });
            b.RegisterCallback<DetachFromPanelEvent>(_ => { if (holding == b) holding = null; });
        }

        /// <summary>A slow frame counts as a short one, or a quick tap in a long frame would be taken for a hold.</summary>
        void TickHold()
        {
            if (holding == null || (heldFor += Mathf.Min(Time.unscaledDeltaTime, 1f / 30f)) < HoldFor) return;
            var b = holding; holding = null;
            if (!ShowTip(b)) return;
            tookHold = b; AudioDirector.Sfx("ui_select");
            if (learnt == true) return;
            learnt = true; if (SaveStore.OnDisk) { PlayerPrefs.SetInt(HeldKey, 1); PlayerPrefs.Save(); }
        }
    }
}
