using System;
using System.IO;
using Aetherdrift.Core;
using UnityEngine;

namespace Aetherdrift
{
    /// <summary>
    /// Two small JSON files in persistentDataPath, suitable for iCloud document sync: the voyage in progress,
    /// and the last finished one, whose ship may be found adrift in the next.
    /// </summary>
    public static class SaveStore
    {
        /// <summary>When false both files live in memory only: a scripted run neither reads nor writes the player's saves.</summary>
        public static bool OnDisk = true;
        static string memoryGame, memoryVoyage;

        /// <summary>Where the files go when a check of the real saving must stay away from the player's own. Null: the usual place.</summary>
        public static string Folder;
        static string PathOf(string file) => Path.Combine(Folder ?? Application.persistentDataPath, file);
        const string GameFile = "vesper.json", VoyageFile = "last_voyage.json";

        public static void Save(SaveGame game) => Write(GameFile, ref memoryGame, JsonUtility.ToJson(game, true));

        /// <summary>The saved game as it was written, even one that cannot be used; Campaign.WhyNotLoad says why. Null when there is no file.</summary>
        public static SaveGame Load()
        {
            string text = Read(GameFile, memoryGame);
            if (text == null) return null;
            try { if (JsonUtility.FromJson<SaveGame>(text) is { } save) return save; }
            catch (ArgumentException e) { Debug.LogWarning("Unreadable save: " + e.Message); }
            return new SaveGame { Version = SaveGame.CurrentVersion, Record = null };
        }

        public static void SaveVoyage(PastVoyage voyage) => Write(VoyageFile, ref memoryVoyage, JsonUtility.ToJson(voyage, true));

        public static PastVoyage LoadVoyage()
        {
            string text = Read(VoyageFile, memoryVoyage);
            if (text == null) return null;
            try { var v = JsonUtility.FromJson<PastVoyage>(text); return v != null && v.Exists && v.LastChoices != null ? v : null; }
            catch (ArgumentException e) { Debug.LogWarning("Unreadable past voyage: " + e.Message); return null; }
        }

        public static void Clear()
        {
            memoryGame = null;
            if (OnDisk && File.Exists(PathOf(GameFile))) File.Delete(PathOf(GameFile));
        }

        static string Read(string file, string memory)
        {
            if (!OnDisk) return memory;
            try { return File.Exists(PathOf(file)) ? File.ReadAllText(PathOf(file)) : null; }
            catch (IOException e) { Debug.LogWarning("Cannot read " + file + ": " + e.Message); return null; }
        }

        static void Write(string file, ref string memory, string text)
        {
            if (!OnDisk) { memory = text; return; }
            string to = PathOf(file), temp = to + ".tmp";
            // A full disk must not stop the game.
            try { File.WriteAllText(temp, text); if (File.Exists(to)) File.Replace(temp, to, null); else File.Move(temp, to); }
            catch (IOException e) { Debug.LogWarning("Cannot save " + file + ": " + e.Message); }
        }
    }
}
