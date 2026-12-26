using System.Collections.Generic;
using Aetherdrift.Core;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace Aetherdrift
{
    /// <summary>Who is talking. Short lines queue as subtitles; a card's own lines are read out in order.</summary>
    public sealed partial class HudController
    {
        const float LongestWait = 20f; // a safety net; the line itself is what a card waits for
        readonly Queue<LineDef> subtitles = new Queue<LineDef>(), reading = new Queue<LineDef>();
        float voiceEnds, voiceLimit, subtitleUntil, readAt, cardDue;
        LineDef speaking;

        // ---- Speech --------------------------------------------------------

        void OnSpoke(LineDef line) => subtitles.Enqueue(line);

        /// <summary>Long enough for the recording, or to read it if there is none.</summary>
        float Say(LineDef line)
        {
            float recorded = AudioDirector.Voice(line.VoiceId), reading = 1.4f + line.Text.Length * 0.052f;
            voiceEnds = Clock + (recorded > 0f ? recorded : reading);
            voiceLimit = voiceEnds + 4f;
            float beat = BeatAfter(line);
            return CardVisible && recorded > 0f ? recorded + beat : Mathf.Max(recorded, reading) + beat;
        }

        /// <summary>Nobody speaks straight after the Marguerite stops.</summary>
        static float BeatAfter(LineDef line) => line.VoiceId == Script.MargueriteSilent.VoiceId ? 1.6f : 0.35f;

        void Speak()
        {
            float now = Clock;
            // The recording has the last word: if it began late or stalled, whoever is next waits for it to finish.
            if (AudioDirector.Speaking && speaking != null && now < voiceLimit)
            {
                float beat = now + BeatAfter(speaking);
                voiceEnds = Mathf.Max(voiceEnds, now + .02f);
                if (readAt < beat && reading.Count > 0) readAt = beat;
                if (SubtitleVisible && subtitleUntil < beat) subtitleUntil = beat;
            }
            CarryStatic(now);
            bool waiting = Game.PendingEvent != null && Live && !MenuUp;
            if (CardVisible || endOpen != Outcome.None)
            {
                if (!MenuUp && reading.Count > 0 && now >= readAt && !AudioDirector.Hushed) { speaking = reading.Dequeue(); readAt = now + Say(speaking); }
                return;
            }
            if (now >= subtitleUntil && !MenuUp)     // nobody starts a line behind the menu
            {
                bool next = subtitles.Count > 0;
                if (next)
                {
                    var line = subtitles.Dequeue();
                    speaking = line; subtitleText.text = line.Text;
                    subtitleUntil = now + Say(line);
                }
                Reveal(subtitle, next);
                if (next) HideTip();     // it would lie across the words
            }
            // Say so when a card is waiting for the line, since a press skips to it.
            if (SubtitleVisible) subtitleSpeaker.text = waiting ? speaking.Speaker + "  <color=#A6B6AC>Tap to go on</color>" : speaking.Speaker;
            bool skip = waiting && (Pointer.current?.press.wasPressedThisFrame ?? false) && !OnMenuButton(Pointer.current.position.ReadValue());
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
                var who = new Label($"<color=#9CCDC6>{line.Speaker}</color>  {role}"); who.AddToClassList("speaker"); into.Add(who);
                var words = new Label(line.Text); words.AddToClassList("speech"); into.Add(words);
                if (!Aetherdrift.Cinematic.EndingFilm.Heard.Contains(line.VoiceId)) reading.Enqueue(line);     // the film has said it already
            }
        }
    }
}
