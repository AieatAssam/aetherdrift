using System.Collections.Generic;
using System.Linq;
using Aetherdrift.Cinematic;
using Aetherdrift.Core;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace Aetherdrift
{
    /// <summary>Everything that stands over the scene: story cards, the end of a chapter, the title, and a chapter's name.</summary>
    public sealed partial class HudController
    {
        Label cardTitle, cardNote, endTitle, endText, endBody, endNote;
        Button goOn, toTitle, resume, renew, titleSound;
        /// <summary>How long the card has been up. A slow frame counts as a short one: the player saw it only once.</summary>
        float cardSeen;
        string cardFor = "", cardOpen = "";
        Outcome endOpen;
        Stage? drawnFor;
        float endDue = -1f, namedAt = -1f, sureUntil = -1f;

        void BindScreens()
        {
            cardTitle = root.Q<Label>("card-title"); cardNote = root.Q<Label>("card-note");
            endTitle = root.Q<Label>("end-title"); endText = root.Q<Label>("end-text"); endBody = root.Q<Label>("end-body"); endNote = root.Q<Label>("end-note");
            goOn = Bind("go-on", GoOn); toTitle = Bind("to-title", () => Leave(Journey.ToTitle));
            resume = Bind("continue", () => { AudioDirector.Sfx("ui_tap"); Journey.Resume(); });
            renew = Bind("new-voyage", Renew); titleSound = Bind("title-sound", ToggleMute);
            about = root.Q<VisualElement>("about-layer");
            Bind("title-about", () => About(true)); Bind("about-close", () => About(false));
            Bind("open-privacy", () => Application.OpenURL(Pages + "PRIVACY.md")); Bind("open-support", () => Application.OpenURL(Pages + "SUPPORT.md"));
        }

        const string Pages = "https://github.com/AieatAssam/the-quiet-dark/blob/main/store/";
        VisualElement about; bool aboutUp;

        void About(bool up)
        {
            AudioDirector.Sfx("ui_tap"); aboutUp = up;
            var list = root.Q<ScrollView>("credits");
            if (up && list.childCount == 0)     // one label a paragraph: a single label cannot hold it all
                foreach (string part in Resources.Load<TextAsset>("Credits").text.Replace("\r", "").Split(new[] { "\n\n" }, System.StringSplitOptions.RemoveEmptyEntries))
                {
                    var words = new Label(part.Trim()) { enableRichText = false }; words.AddToClassList("note"); list.Add(words);
                }
            list.scrollOffset = Vector2.zero; Refresh();
        }

        void Leave(System.Action by) { if (Journey.Leaving) return; AudioDirector.Sfx("ui_tap"); AudioDirector.StopVoice(); reading.Clear(); subtitles.Clear(); speaking = null; subtitle.style.display = DisplayStyle.None; CarryStatic(Clock); by(); }

        // ---- Title and chapter name ----------------------------------------

        void Renew()
        {
            // Two presses to throw a voyage away, one if there is nothing to lose.
            if (Journey.CanContinue && Game.State.Outcome != Outcome.Ending && Clock > sureUntil) { sureUntil = Clock + 4f; AudioDirector.Sfx("ui_tap"); RefreshTitle(); return; }
            Leave(Journey.NewVoyage);
        }

        static string Number(int n) => n switch { 1 => "One", 2 => "Two", 3 => "Three", 4 => "Four", _ => n.ToString() };
        static string Place(ChapterDefinition c) => c.Number switch { 1 => "The Emerald Shallows, six years after", 2 => "The Amber Drift", 3 => "The Indigo Rim", _ => "The Harbour" };

        void RefreshTitle()
        {
            bool up = Journey.Stage == Stage.Title; aboutUp &= up;
            Reveal(titles, up && !aboutUp); Reveal(about, aboutUp);
            if (!up) return;
            var g = Game; var s = g.State;
            Show(resume, Journey.CanContinue);
            string where = s.Outcome == Outcome.Ending ? "The end of the voyage" : s.Outcome == Outcome.Lost ? $"Chapter {Number(g.Chapter.Number)}, lost on turn {s.Turn}" : s.Outcome != Outcome.None ? $"Chapter {Number(g.Chapter.Number)}, finished" : $"Chapter {Number(g.Chapter.Number)}, turn {s.Turn}";
            resume.text = $"Continue\n<size=13>{where}</size>";
            renew.text = Clock <= sureUntil ? "Start again?\n<size=13>Press once more. The saved voyage will be lost.</size>" : "New voyage";
            renew.EnableInClassList("primary", !Journey.CanContinue);
            titleSound.text = AudioDirector.Muted ? "Sound is off" : "Sound is on";
            var problem = root.Q<Label>("title-problem"); problem.text = Journey.Problem == null ? "" : Journey.Problem + " Start a new voyage."; Show(problem, Journey.Problem != null);
        }

        /// <summary>From here the chapter is played: reset what the last screen left behind.</summary>
        void OpenPlay() { snapNumbers = true; namedAt = -1f; Refresh(); }

        /// <summary>True while the title or the chapter's name is up and nothing below it should run.</summary>
        bool UpdateScreens(Keyboard k)
        {
            // Leaving the title waits for the dark, so the screen is drawn again when the change really comes.
            if (drawnFor != Journey.Stage) { drawnFor = Journey.Stage; OpenPlay(); }
            if (Journey.Stage == Stage.Title)
            {
                if (aboutUp && k != null && k.escapeKey.wasPressedThisFrame) About(false);
                if (sureUntil > 0f && Clock > sureUntil) { sureUntil = -1f; RefreshTitle(); }
                return true;
            }
            bool naming = Journey.Stage == Stage.Card;
            if (naming)
            {
                if (namedAt < 0f)
                {
                    namedAt = Clock; var c = Game.Chapter;
                    root.Q<Label>("chapter-number").text = $"Chapter {Number(c.Number)}"; root.Q<Label>("chapter-title").text = c.Title; var place = root.Q<Label>("chapter-place"); place.text = Place(c); Show(place, place.text != c.Title);
                    Refresh();
                }
                Reveal(this.naming, true);
                float up = Clock - namedAt;
                bool skip = up > .8f && ((Pointer.current?.press.wasPressedThisFrame ?? false) || k != null && k.spaceKey.wasPressedThisFrame);
                if (up < 4.2f && !skip) return true;
                Journey.Stage = Stage.Play; drawnFor = Stage.Play; OpenPlay();
            }
            Reveal(this.naming, false);
            return false;
        }

        // ---- Story cards ---------------------------------------------------

        void OpenCard()
        {
            var c = Game.Card;
            cardOpen = c.Id; cardSeen = 0f;
            AudioDirector.Sfx("card_open");
            cardTitle.text = Unbroken(c.Title);
            ReadOut(cardLines, c.Lines);
            cardNote.text = c.Note; Show(cardNote, !string.IsNullOrEmpty(c.Note));
            Refresh();
        }

        /// <summary>A title never leaves one short word alone on its last line.</summary>
        static string Unbroken(string title) { int at = title.LastIndexOf(' '); return at < 0 || title.Length - at > 8 ? title : title.Substring(0, at) + "\u00a0" + title.Substring(at + 1); }

        void DoChoose(int index)
        {
            // The second half of an impatient double tap must not decide anything.
            if (Game.PendingEvent == null || cardSeen < .4f) return;
            string why = Game.WhyNotChoose(index);
            if (why != null) { Refuse(why); return; }
            // The card's voice stops when it is answered, before anyone replies.
            reading.Clear(); speaking = null; AudioDirector.StopVoice();
            whyNot = ""; cued = false;
            if (Game.Choose(index) && !cued) AudioDirector.Sfx("ui_tap");
        }

        void RefreshCard()
        {
            var c = Game.Card; string due = c?.Id ?? "";
            if (due != cardFor) { cardFor = due; cardOpen = ""; cardDue = Clock + LongestWait; }
            Reveal(card, CardVisible); card.EnableInClassList("long", c != null && (c.Choices.Count > 3 || c.Choices.Count == 3 && (c.Note ?? "").Length + c.Lines.Sum(l => l.Text.Length) > 330));
            // While a card is on its way the sheet is gone too: nothing on it could be used.
            Reveal(sheet, c == null && Live);
            choiceCells.Set(!CardVisible ? new List<Cells.Cell>() : c.Choices.Select((x, i) => new Cells.Cell
            {
                Key = i.ToString(), Name = x.Label, Detail = x.Hint, Blocked = x.Blocked, Deadly = x.Deadly, Tip = "", Act = () => DoChoose(i)
            }).ToList());
        }

        // ---- The end of a chapter ------------------------------------------

        /// <summary>Lost, her lights go out deck by deck, and that is the whole of what is shown. Nothing may cover it.</summary>
        static float Hold(Outcome o) => o == Outcome.Lost ? 3.4f : o == Outcome.Ending ? Journey.FilmSeen ? .3f : 2.8f : 1.1f;

        void RefreshEnd()
        {
            var o = Game.State.Outcome;
            if (o == Outcome.None || endOpen == o) return;
            // A moment to see what happened before anyone puts it into words.
            if (endDue < 0f) { endDue = Clock + (Hold(o)); end.schedule.Execute(Refresh).StartingIn((long)(Hold(o) * 1000f) + 50); }
            if (Clock < endDue) return;
            if (o == Outcome.Ending && !Journey.FilmSeen) { AudioDirector.StopVoice(); Journey.PlayFilm(); return; }
            endOpen = o;
            var view = Game.Ending; var s = Game.State; var next = Journey.Campaign.NextChapter;
            endTitle.text = Unbroken(view.Title); endText.text = view.Text; Show(endText, view.Text != "");
            ReadOut(endLines, view.Lines);
            endBody.text = view.Summary; Show(endBody, view.Summary != "");
            endNote.text = o == Outcome.Lost ? "The chapter starts again from its beginning. What you did before it stands."
                : o == Outcome.Ending ? "The voyage is over. Its log is kept on this device."
                : $"Turn {s.Turn}. {Units(s.Isotopes, "isotope")} and {s.Alloy} alloy go with you.";
            goOn.text = o == Outcome.Lost ? "Try the chapter again" : o == Outcome.Ending ? "Back to the title" : next != null ? $"Go on to Chapter {Number(next.Number)}" : "Back to the title";
            Show(toTitle, o != Outcome.Ending && next != null || o == Outcome.Lost);
            Reveal(end, true);
            if (o == Outcome.Ending) EndingFilm.Release();     // the harbour comes back behind the words
        }

        void GoOn()
        {
            var o = Game.State.Outcome;
            Leave(o == Outcome.Lost ? Journey.Retry : o != Outcome.Ending && Journey.Campaign.NextChapter != null ? Journey.Next : (System.Action)Journey.ToTitle);
        }
    }
}
