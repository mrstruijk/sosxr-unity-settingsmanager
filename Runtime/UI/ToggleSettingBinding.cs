using UnityEngine;
using UnityEngine.UI;


namespace SOSXR.SettingsManager.UI
{
    /// <summary>Binds a Toggle to a <see cref="BoolSetting" />.</summary>
    [AddComponentMenu("SOSXR/Settings/UI/Toggle Setting Binding")]
    public class ToggleSettingBinding : SettingBindingBase<BoolSetting, bool>
    {
        [SerializeField] private Toggle m_toggle;


        private void Reset()
        {
            m_toggle = GetComponentInChildren<Toggle>();
        }


        protected override void Subscribe()
        {
            if (m_toggle != null)
            {
                m_toggle.onValueChanged.AddListener(SetSettingValue);
            }
        }


        protected override void Unsubscribe()
        {
            if (m_toggle != null)
            {
                m_toggle.onValueChanged.RemoveListener(SetSettingValue);
            }
        }


        protected override void Refresh(bool value)
        {
            if (m_toggle != null)
            {
                m_toggle.SetIsOnWithoutNotify(value);
            }
        }
    }
}
