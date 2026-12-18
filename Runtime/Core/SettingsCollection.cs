using System.Collections.Generic;
using UnityEngine;


namespace SOSXR.SettingsManager
{
    /// <summary>
    ///     The settings of a game. <see cref="SettingsController" /> applies all of them at start, so settings take effect
    ///     even when no settings menu is open.
    /// </summary>
    [CreateAssetMenu(fileName = "SettingsCollection", menuName = PackageConstants.CreateMenuRoot + "Settings Collection", order = 0)]
    public class SettingsCollection : ScriptableObject
    {
        [SerializeField] private List<Setting> m_settings = new();

        public IReadOnlyList<Setting> Settings => m_settings;


        public void ApplyAll()
        {
            foreach (var setting in m_settings)
            {
                if (setting != null)
                {
                    setting.ApplyCurrent();
                }
            }
        }


        public void ResetAllToDefault()
        {
            foreach (var setting in m_settings)
            {
                if (setting != null)
                {
                    setting.ResetToDefault();
                }
            }
        }


        public Setting Find(string key)
        {
            foreach (var setting in m_settings)
            {
                if (setting != null && setting.Key == key)
                {
                    return setting;
                }
            }

            return null;
        }


        /// <summary>Returns the first key used by more than one setting, or null.</summary>
        public string FindDuplicateKey()
        {
            var seen = new HashSet<string>();

            foreach (var setting in m_settings)
            {
                if (setting != null && !seen.Add(setting.Key))
                {
                    return setting.Key;
                }
            }

            return null;
        }


        internal void SetSettings(IEnumerable<Setting> settings)
        {
            m_settings = new List<Setting>(settings);
        }


        private void OnValidate()
        {
            var duplicate = FindDuplicateKey();

            if (duplicate != null)
            {
                Debug.LogWarning($"[SettingsManager] '{name}' has more than one setting with key '{duplicate}'. They share one stored value.", this);
            }
        }
    }
}
