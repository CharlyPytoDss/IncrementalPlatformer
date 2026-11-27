using System;
using System.IO;
using UnityEngine;

namespace Game.Core
{
    /// <summary>
    /// Lecture/écriture de la sauvegarde en JSON dans Application.persistentDataPath
    /// (sous Windows : %USERPROFILE%\AppData\LocalLow\&lt;Company&gt;\&lt;Product&gt;\save.json).
    /// </summary>
    public static class SaveSystem
    {
        const string FileName = "save.json";

        public static string FilePath => Path.Combine(Application.persistentDataPath, FileName);

        public static string ToJson(SaveData data) => JsonUtility.ToJson(data);

        public static SaveData FromJson(string json)
        {
            if (string.IsNullOrWhiteSpace(json)) return null;
            var data = JsonUtility.FromJson<SaveData>(json);
            // JsonUtility recrée un objet vide pour un champ null : on le remet à null.
            if (data != null && data.bestLap != null && !data.bestLap.IsValid) data.bestLap = null;
            return data;
        }

        public static void Save(SaveData data)
        {
            try
            {
                string tmp = FilePath + ".tmp";
                File.WriteAllText(tmp, ToJson(data));
                if (File.Exists(FilePath)) File.Delete(FilePath);
                File.Move(tmp, FilePath);
            }
            catch (Exception e)
            {
                Debug.LogError($"[Save] Échec de la sauvegarde : {e.Message}");
            }
        }

        public static SaveData Load()
        {
            try
            {
                return File.Exists(FilePath) ? FromJson(File.ReadAllText(FilePath)) : null;
            }
            catch (Exception e)
            {
                Debug.LogError($"[Save] Sauvegarde illisible, on repart de zéro : {e.Message}");
                return null;
            }
        }

        public static void Delete()
        {
            if (File.Exists(FilePath)) File.Delete(FilePath);
        }
    }
}
