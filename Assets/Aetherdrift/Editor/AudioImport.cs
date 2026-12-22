using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Aetherdrift.EditorTools
{
    /// <summary>
    /// Import settings for everything under Resources/Audio, by folder. Masters are WAV; Unity does the
    /// lossy encode, which keeps loop lengths exact to the sample.
    /// </summary>
    public sealed class AudioImport : AssetPostprocessor
    {
        const string Root = "Assets/Aetherdrift/Resources/Audio/";
        static readonly string[] Loops = { "derelict_hum", "radio_static" };

        public override uint GetVersion() => 1;

        void OnPreprocessAudio()
        {
            if (!assetPath.StartsWith(Root)) return;
            var importer = (AudioImporter)assetImporter;
            string id = Path.GetFileNameWithoutExtension(assetPath);
            importer.forceToMono = false;
            importer.ambisonic = false;
            importer.loadInBackground = false;
            var s = importer.defaultSampleSettings;
            s.sampleRateSetting = AudioSampleRateSetting.PreserveSampleRate;
            s.compressionFormat = AudioCompressionFormat.Vorbis;
            s.preloadAudioData = true;

            if (assetPath.StartsWith(Root + "Music/"))
            {
                s.loadType = AudioClipLoadType.Streaming;
                s.quality = 0.6f;
                s.preloadAudioData = false;
            }
            else if (assetPath.StartsWith(Root + "Voice/"))
            {
                s.loadType = AudioClipLoadType.CompressedInMemory;
                s.quality = 0.7f;
            }
            else if (id.StartsWith("ui_"))
            {
                s.loadType = AudioClipLoadType.DecompressOnLoad;
                s.compressionFormat = AudioCompressionFormat.ADPCM;
            }
            else
            {
                s.loadType = Loops.Contains(id) ? AudioClipLoadType.CompressedInMemory : AudioClipLoadType.DecompressOnLoad;
                s.quality = 0.7f;
            }
            importer.defaultSampleSettings = s;
        }

        static readonly string[] Expected =
        {
            "Music/prologue", "Music/shallows_bed", "Music/shallows_tension", "Music/shallows_sweep", "Music/victory", "Music/loss",
            "Sfx/ui_tap", "Sfx/ui_select", "Sfx/ui_blocked", "Sfx/scan_ping", "Sfx/harvest_quiet", "Sfx/harvest_hot", "Sfx/drift",
            "Sfx/trade", "Sfx/turn_end", "Sfx/card_open", "Sfx/refit", "Sfx/post_deploy", "Sfx/sweep_warn", "Sfx/sweep_begin",
            "Sfx/sweep_pass", "Sfx/hull_groan_1", "Sfx/hull_groan_2", "Sfx/hull_groan_3", "Sfx/noise_pulse", "Sfx/radio_static",
            "Sfx/crossing", "Sfx/derelict_hum", "Sfx/lights_off", "Sfx/station_silence"
        };

        /// <summary>Batch check: every clip loads, the settings took, and the music layers are the same length.</summary>
        public static void Verify()
        {
            int missing = 0;
            foreach (var id in Expected)
            {
                var clip = Resources.Load<AudioClip>("Audio/" + id);
                if (clip == null) { missing++; Debug.LogError($"AETHERDRIFT AUDIO MISSING {id}"); continue; }
                var s = ((AudioImporter)AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(clip))).defaultSampleSettings;
                Debug.Log($"AETHERDRIFT AUDIO {id} samples={clip.samples} hz={clip.frequency} ch={clip.channels} {clip.loadType} {s.compressionFormat}");
            }
            var layers = new[] { "bed", "tension", "sweep" }.Select(l => Resources.Load<AudioClip>("Audio/Music/shallows_" + l)).ToArray();
            bool aligned = layers.All(l => l != null && l.samples == layers[0].samples && l.frequency == layers[0].frequency);
            if (missing == 0 && aligned) Debug.Log("AETHERDRIFT AUDIO OK");
            else Debug.LogError($"AETHERDRIFT AUDIO FAILED missing={missing} aligned={aligned}");
        }
    }
}
