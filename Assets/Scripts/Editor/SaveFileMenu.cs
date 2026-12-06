using System.IO;
using ImCooked.Core;
using UnityEditor;
using UnityEngine;

namespace ImCooked.EditorTools
{
    /// <summary>Shows where the game keeps save.json, to check what a run wrote.</summary>
    public static class SaveFileMenu
    {
        [MenuItem("I Am Cooked/Reveal Save File")]
        public static void Reveal()
        {
            var path = SaveService.FilePath;
            if (File.Exists(path))
            {
                EditorUtility.RevealInFinder(path);
                return;
            }

            Debug.Log($"No save file yet. The first finished recipe writes it to {path}.");
            EditorUtility.RevealInFinder(Application.persistentDataPath);
        }
    }
}
