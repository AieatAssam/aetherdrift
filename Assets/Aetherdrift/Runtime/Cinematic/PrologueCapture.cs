using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace Aetherdrift.Cinematic
{
    /// <summary>
    /// Checks a player build:  Aetherdrift -prologue FOLDER   plays in real time, saves a picture every 4 s, logs frame times, quits.
    /// Extras: -prologuefrom SECONDS; -prologueskip press|hold (sends real key events); -prologuenovsync; -prologueload (go on into the game, then quit).
    /// </summary>
    public sealed class PrologueCapture : MonoBehaviour
    {
        string folder, skip; float every = 4f; readonly List<float> frames = new List<float>(16000); readonly List<(float at, float ms)> slow = new List<(float, float)>(); readonly Dictionary<Shot, List<float>> shots = new Dictionary<Shot, List<float>>(); float drift; bool measuring, finished; int ignore;

        void Awake()
        {
            var a = Environment.GetCommandLineArgs(); int i = Array.IndexOf(a, "-prologue"); if (i < 0 || i + 1 >= a.Length) { Destroy(this); return; }
            folder = a[i + 1]; Directory.CreateDirectory(folder); Application.runInBackground = true;
            i = Array.IndexOf(a, "-prologueskip"); if (i >= 0 && i + 1 < a.Length) skip = a[i + 1];
            i = Array.IndexOf(a, "-prologueevery"); if (i >= 0 && i + 1 < a.Length) every = float.Parse(a[i + 1], CultureInfo.InvariantCulture);
            if (Array.IndexOf(a, "-prologuenovsync") >= 0) { QualitySettings.vSyncCount = 0; Application.targetFrameRate = -1; }
            if (Screen.height > Screen.width) HudController.SafeAreaOverride = new Rect(0, Screen.height * 34f / 932f, Screen.width, Screen.height * (932f - 59f - 34f) / 932f);
            var player = GetComponent<ProloguePlayer>(); if (Array.IndexOf(a, "-prologueload") >= 0) { DontDestroyOnLoad(new GameObject("Load check", typeof(PrologueLoadCheck))); } else player.Finished += () => finished = true;
            if (Array.IndexOf(a, "-prologuewav") >= 0) Camera.main.gameObject.AddComponent<PrologueTape>().Path = Path.Combine(folder, "mix.wav");
            Debug.Log($"PROLOGUE quality {QualitySettings.names[QualitySettings.GetQualityLevel()]} {Screen.width}x{Screen.height} dpi {Screen.dpi}");
        }

        void Update() { if (measuring && Time.unscaledDeltaTime > .2f) Debug.Log($"PROLOGUE stall {Time.unscaledDeltaTime * 1000f:F0} ms at film {GetComponent<ProloguePlayer>().Now:F2}, {DateTime.Now:HH:mm:ss.f}, main thread {FrameTimingMain():F0} ms, focused {Application.isFocused}"); if (measuring) { if (ignore > 0) ignore--; else { float ms = Time.unscaledDeltaTime * 1000f; frames.Add(ms); if (GetComponent<ProloguePlayer>().Now > 1) drift = Mathf.Max(drift, Mathf.Abs(GetComponent<ProloguePlayer>().Drift)); var shot = GetComponent<ProloguePlayer>().Director.ShotAt(GetComponent<ProloguePlayer>().Now); if (!shots.TryGetValue(shot, out var l)) shots[shot] = l = new List<float>(); l.Add(ms); if (ms > 25f) slow.Add((GetComponent<ProloguePlayer>().Now, ms)); } } }

        static float FrameTimingMain() { FrameTimingManager.CaptureFrameTimings(); var f = new FrameTiming[1]; return FrameTimingManager.GetLatestTimings(1, f) > 0 ? (float)f[0].cpuMainThreadFrameTime : -1; }

        IEnumerator Start()
        {
            var player = GetComponent<ProloguePlayer>(); while (!player.Running) yield return null;
            float began = Time.realtimeSinceStartup, first = player.Now; measuring = true; ignore = 3; float next = Mathf.Ceil(player.Now / every) * every;
            if (skip != null) yield return Skip(player);
            while (!finished)
            {
                if (player.Now >= next)
                {
                    yield return new WaitForEndOfFrame(); var t = ScreenCapture.CaptureScreenshotAsTexture();
                    File.WriteAllBytes(Path.Combine(folder, $"t{next:000.0}.png"), t.EncodeToPNG()); Destroy(t); next += every; ignore = 4;
                    while (player.Now >= next) next += every;
                }
                yield return null;
            }
            measuring = false; frames.Sort(); int n = frames.Count;
            if (n > 0) Debug.Log($"PROLOGUE frame ms median {frames[n / 2]:F2} / p99 {frames[(int)(n * .99f)]:F2} max {frames[n - 1]:F1} over {n} frames at {Screen.width}x{Screen.height}, vsync {QualitySettings.vSyncCount}");
            Debug.Log($"PROLOGUE clock: film {player.Now - first:F2} s, wall {Time.realtimeSinceStartup - began:F2} s, worst distance from score {drift * 1000:F0} ms");
            foreach (var s in shots) { s.Value.Sort(); int c = s.Value.Count; Debug.Log($"PROLOGUE shot {s.Key}: median {s.Value[c / 2]:F2} / p99 {s.Value[(int)(c * .99f)]:F2} ms"); }
            Debug.Log($"PROLOGUE frames over 25 ms: {slow.Count} of {n}");
            if (Camera.main.TryGetComponent<PrologueTape>(out var tape)) tape.Save();
            Debug.Log("PROLOGUE done"); Application.Quit();
        }

        IEnumerator Skip(ProloguePlayer player)
        {
            var k = InputSystem.AddDevice<Keyboard>(); yield return new WaitForSecondsRealtime(3);
            void Send(bool down) => InputSystem.QueueStateEvent(k, down ? new KeyboardState(Key.Space) : new KeyboardState());
            Send(true); yield return new WaitForSecondsRealtime(skip == "hold" ? 1.2f : .1f); Send(false); yield return new WaitForSecondsRealtime(.6f);
            if (skip != "hold")
            {
                Debug.Log($"PROLOGUE first press: shown {player.SkipShown}, leaving {player.Leaving}");
                yield return new WaitForEndOfFrame(); var t = ScreenCapture.CaptureScreenshotAsTexture(); File.WriteAllBytes(Path.Combine(folder, "skip.png"), t.EncodeToPNG()); Destroy(t);
                Send(true); yield return new WaitForSecondsRealtime(.1f); Send(false); yield return new WaitForSecondsRealtime(.2f);
            }
            Debug.Log($"PROLOGUE after {skip}: leaving {player.Leaving}");
        }
    }

    /// <summary>-prologuewav: records the final mix to mix.wav and leaves the speakers silent.</summary>
    sealed class PrologueTape : MonoBehaviour
    {
        public string Path; readonly List<float[]> blocks = new List<float[]>(12000); int channels = 2, rate;
        void Awake() { rate = AudioSettings.outputSampleRate; }
        void OnAudioFilterRead(float[] data, int ch) { channels = ch; var b = new float[data.Length]; Array.Copy(data, b, b.Length); lock (blocks) blocks.Add(b); Array.Clear(data, 0, data.Length); }
        public void Save()
        {
            lock (blocks)
            {
                int n = 0; foreach (var b in blocks) n += b.Length;
                using var w = new BinaryWriter(File.Create(Path)); void Tag(string s) { foreach (char c in s) w.Write((byte)c); }
                Tag("RIFF"); w.Write(36 + n * 2); Tag("WAVEfmt "); w.Write(16); w.Write((short)1); w.Write((short)channels); w.Write(rate); w.Write(rate * channels * 2); w.Write((short)(channels * 2)); w.Write((short)16); Tag("data"); w.Write(n * 2);
                foreach (var b in blocks) foreach (float x in b) w.Write((short)(Mathf.Clamp(x, -1, 1) * 32767));
            }
        }
    }

    sealed class PrologueLoadCheck : MonoBehaviour
    {
        IEnumerator Start()
        {
            while (UnityEngine.SceneManagement.SceneManager.GetActiveScene().name != "EmeraldShallows") yield return null;
            // Never touch the player's real save.
            GameRoot.Instance.Persist = false; yield return new WaitForSecondsRealtime(4);
            Debug.Log($"PROLOGUE game loaded, veil gone {FindAnyObjectByType<PrologueVeil>() == null}"); Debug.Log("PROLOGUE done"); Application.Quit();
        }
    }
}
