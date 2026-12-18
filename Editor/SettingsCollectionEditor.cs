using System.Linq;
using UnityEditor;
using UnityEngine;


namespace SOSXR.SettingsManager.Editor
{
    [CustomEditor(typeof(SettingsCollection))]
    public class SettingsCollectionEditor : UnityEditor.Editor
    {
        public override void OnInspectorGUI()
        {
            base.OnInspectorGUI();

            var collection = (SettingsCollection) target;
            var duplicate = collection.FindDuplicateKey();

            if (duplicate != null)
            {
                EditorGUILayout.HelpBox($"More than one setting uses the key '{duplicate}'.", MessageType.Warning);
            }

            EditorGUILayout.Space();

            if (GUILayout.Button("Add all Settings in project"))
            {
                Undo.RecordObject(collection, "Add all Settings");

                var found = AssetDatabase.FindAssets("t:" + nameof(Setting))
                                         .Select(AssetDatabase.GUIDToAssetPath)
                                         .Select(AssetDatabase.LoadAssetAtPath<Setting>)
                                         .Where(s => s != null);

                collection.SetSettings(collection.Settings.Where(s => s != null).Concat(found).Distinct().OrderBy(s => s.name));
                EditorUtility.SetDirty(collection);
            }

            if (GUILayout.Button("Reset all to default"))
            {
                collection.ResetAllToDefault();
                SettingsStore.Default.Save();
            }
        }
    }
}
