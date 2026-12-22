using System;
using System.IO;
using Aetherdrift.Core;
using UnityEngine;

namespace Aetherdrift
{
    /// <summary>One small JSON file in persistentDataPath, suitable for iCloud document sync.</summary>
    public static class SaveStore
    {
        static string FilePath => Path.Combine(Application.persistentDataPath, "vesper.json");

        public static void Save(GameState state)
        {
            string temp = FilePath + ".tmp";
            File.WriteAllText(temp, JsonUtility.ToJson(state, true));
            if (File.Exists(FilePath)) File.Replace(temp, FilePath, null);
            else File.Move(temp, FilePath);
        }

        public static GameState Load()
        {
            if (!File.Exists(FilePath)) return null;
            try
            {
                var s = JsonUtility.FromJson<GameState>(File.ReadAllText(FilePath));
                return s != null && s.Version == GameState.CurrentVersion && s.Outcome == Outcome.Playing ? s : null;
            }
            catch (ArgumentException e)
            {
                Debug.LogWarning("Ignoring unreadable save: " + e.Message);
                return null;
            }
        }

        public static void Clear() { if (File.Exists(FilePath)) File.Delete(FilePath); }
    }
}
