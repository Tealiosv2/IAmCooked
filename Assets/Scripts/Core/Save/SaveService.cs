using System;
using System.IO;
using UnityEngine;

namespace ImCooked.Core
{
    /// <summary>
    /// The single auto-save slot: JSON in persistentDataPath, which is where GDD 16.3 puts it on Windows and macOS
    /// (&lt;Company&gt;/IAmCooked/save.json). It loads once, caches the save, and writes only when asked: after every
    /// recipe and when the Options screen closes.
    /// </summary>
    public static class SaveService
    {
        private const string FileName = "save.json";

        private static SaveModel _current;
        private static string _path;

        public static string FilePath => _path ?? Path.Combine(Application.persistentDataPath, FileName);

        public static SaveModel Current => _current ??= Load();

        /// <summary>Points the service at another file, so tests never touch real progress. Null goes back.</summary>
        public static void UsePath(string path)
        {
            _path = path;
            _current = null;
        }

        public static SaveModel Load()
        {
            if (!File.Exists(FilePath))
            {
                return new SaveModel();
            }

            try
            {
                var model = JsonUtility.FromJson<SaveModel>(File.ReadAllText(FilePath));
                if (model != null)
                {
                    return model;
                }
            }
            catch (Exception e)
            {
                Debug.LogWarning($"SaveService: couldn't read {FilePath}: {e.Message}");
            }

            // Kept aside rather than overwritten by the next save, so a damaged file can still be recovered by hand.
            var backup = FilePath + ".bad";
            Debug.LogWarning($"SaveService: starting a fresh save; the unreadable one is now {backup}.");
            File.Copy(FilePath, backup, true);
            return new SaveModel();
        }

        /// <summary>Writes the save. Returns false (and logs) if the file couldn't be written.</summary>
        public static bool Save()
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(FilePath));
                File.WriteAllText(FilePath, JsonUtility.ToJson(Current, true));
                return true;
            }
            catch (Exception e)
            {
                Debug.LogError($"SaveService: couldn't write {FilePath}: {e.Message}");
                return false;
            }
        }

        /// <summary>Reset Cookbook: clears ranks and unlocks, keeps the options, and saves.</summary>
        public static void ResetProgress()
        {
            Current.ClearProgress();
            Save();
        }

        // Statics outlive a play session when domain reload is disabled, so start each one from the file.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            _current = null;
            _path = null;
        }
    }
}
