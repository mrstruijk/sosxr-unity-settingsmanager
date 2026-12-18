using System.IO;
using UnityEditor;
using UnityEngine;


namespace SOSXR.SettingsManager.Editor
{
    internal static class SettingsMenu
    {
        private const string Root = "Tools/SOSXR/Settings Manager/";


        [MenuItem(Root + "Show Settings File")]
        private static void ShowFile()
        {
            var path = SettingsStore.Default.FilePath;
            EditorUtility.RevealInFinder(File.Exists(path) ? path : Path.GetDirectoryName(path));
        }


        [MenuItem(Root + "Delete Saved Settings")]
        private static void DeleteFile()
        {
            var path = SettingsStore.Default.FilePath;

            if (!EditorUtility.DisplayDialog("Delete saved settings", $"Delete '{path}'? Every setting returns to its default.", "Delete", "Cancel"))
            {
                return;
            }

            if (File.Exists(path))
            {
                File.Delete(path);
            }

            SettingsStore.ReloadDefault();
            Debug.Log("[SettingsManager] Deleted saved settings.");
        }
    }
}
