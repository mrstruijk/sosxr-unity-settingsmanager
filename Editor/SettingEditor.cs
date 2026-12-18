using UnityEditor;
using UnityEngine;


namespace SOSXR.SettingsManager.Editor
{
    /// <summary>Shows a setting's stored value under its fields, with a reset button.</summary>
    [CustomEditor(typeof(Setting), true)]
    public class SettingEditor : UnityEditor.Editor
    {
        public override void OnInspectorGUI()
        {
            base.OnInspectorGUI();

            var setting = (Setting) target;

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Stored value", EditorStyles.boldLabel);

            using (new EditorGUI.DisabledScope(true))
            {
                EditorGUILayout.TextField("Key", setting.Key);
                EditorGUILayout.TextField("Value", setting.SerializedValue);
            }

            if (GUILayout.Button("Reset to default"))
            {
                setting.ResetToDefault();
                SettingsStore.Default.Save();
            }

            if (Application.isPlaying)
            {
                Repaint();
            }
        }
    }
}
