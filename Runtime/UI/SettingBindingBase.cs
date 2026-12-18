using TMPro;
using UnityEngine;


namespace SOSXR.SettingsManager.UI
{
    /// <summary>
    ///     Base of the uGUI bindings. Keeps a control and a setting in sync both ways: the control changes the setting, and
    ///     a change from anywhere else (code, a reset button, another menu) updates the control.
    /// </summary>
    /// <remarks>
    ///     These are plain uGUI controls, so they work in a world-space Canvas on Meta Quest. Give the Canvas a
    ///     TrackedDeviceGraphicRaycaster and use an XR UI Input Module on the EventSystem (XR Interaction Toolkit).
    /// </remarks>
    public abstract class SettingBindingBase<TSetting, T> : MonoBehaviour where TSetting : Setting<T>
    {
        [SerializeField] private TSetting m_setting;
        [Tooltip("Optional. Shows the setting's display name.")]
        [SerializeField] private TMP_Text m_nameLabel;

        public TSetting Setting => m_setting;


        protected virtual void OnEnable()
        {
            if (m_setting == null)
            {
                Debug.LogWarning($"[SettingsManager] {GetType().Name} on '{name}' has no setting.", this);

                return;
            }

            if (m_nameLabel != null)
            {
                m_nameLabel.text = m_setting.DisplayName;
            }

            m_setting.Changed += HandleSettingChanged;
            Subscribe();
            Refresh(m_setting.Value);
        }


        protected virtual void OnDisable()
        {
            if (m_setting != null)
            {
                m_setting.Changed -= HandleSettingChanged;
            }

            Unsubscribe();
        }


        /// <summary>Hook up the control's change event.</summary>
        protected abstract void Subscribe();


        protected abstract void Unsubscribe();


        /// <summary>Show <paramref name="value" /> in the control without raising its change event.</summary>
        protected abstract void Refresh(T value);


        protected void SetSettingValue(T value)
        {
            if (m_setting != null)
            {
                m_setting.Value = value;
            }
        }


        private void HandleSettingChanged(T value)
        {
            Refresh(value);
        }
    }
}
