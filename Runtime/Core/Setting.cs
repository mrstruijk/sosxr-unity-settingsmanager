using System;
using UnityEngine;


namespace SOSXR.SettingsManager
{
    /// <summary>
    ///     Base class of all settings. A setting is a ScriptableObject asset, so UI, game code and other assets can all
    ///     reference the same setting. The runtime value is not stored in the asset; it lives in
    ///     <see cref="SettingsStore.Default" />.
    /// </summary>
    public abstract class Setting : ScriptableObject
    {
        [Tooltip("Unique key in the settings file. Filled with the asset name when empty. Changing it orphans the stored value.")]
        [SerializeField] private string m_key;
        [Tooltip("Label shown in settings UI. The asset name when empty.")]
        [SerializeField] private string m_displayName;
        [TextArea]
        [SerializeField] private string m_description;

        public string Key => string.IsNullOrWhiteSpace(m_key) ? name : m_key;
        public string DisplayName => string.IsNullOrWhiteSpace(m_displayName) ? name : m_displayName;
        public string Description => m_description;

        /// <summary>The current value as stored in the settings file.</summary>
        public abstract string SerializedValue { get; }

        /// <summary>Raised after the value changed, for code that does not know the value type.</summary>
        public event Action<Setting> ValueChanged;


        /// <summary>Restores the default value and removes the stored value from the settings file.</summary>
        public abstract void ResetToDefault();


        /// <summary>
        ///     Loads the value if needed and pushes it to whatever the setting controls (a mixer, the quality level, the
        ///     input bindings). <see cref="SettingsController" /> calls this for every setting at Start.
        /// </summary>
        public abstract void ApplyCurrent();


        /// <summary>Override to push the value to the engine. Called on <see cref="ApplyCurrent" /> and on every change.</summary>
        protected virtual void Apply()
        {
        }


        protected void RaiseValueChanged()
        {
            ValueChanged?.Invoke(this);
        }


        protected virtual void OnValidate()
        {
            // Pin the key so renaming the asset later keeps the stored value.
            if (string.IsNullOrWhiteSpace(m_key))
            {
                m_key = name;
            }
        }
    }
}
