using System.Linq;
using TMPro;
using UnityEngine;


namespace SOSXR.SettingsManager.UI
{
    /// <summary>
    ///     Binds a TMP_Dropdown to a <see cref="ChoiceSetting" />. Fills the dropdown with the setting's options.
    ///     In VR, prefer <see cref="ChoiceStepperBinding" />; if you use a dropdown, keep its list inside the panel.
    /// </summary>
    [AddComponentMenu("SOSXR/Settings/UI/Dropdown Setting Binding")]
    public class DropdownSettingBinding : SettingBindingBase<ChoiceSetting, int>
    {
        [SerializeField] private TMP_Dropdown m_dropdown;


        private void Reset()
        {
            m_dropdown = GetComponentInChildren<TMP_Dropdown>();
        }


        protected override void Subscribe()
        {
            if (m_dropdown == null)
            {
                return;
            }

            m_dropdown.ClearOptions();
            m_dropdown.AddOptions(Setting.Options.ToList());
            m_dropdown.onValueChanged.AddListener(SetSettingValue);
        }


        protected override void Unsubscribe()
        {
            if (m_dropdown != null)
            {
                m_dropdown.onValueChanged.RemoveListener(SetSettingValue);
            }
        }


        protected override void Refresh(int value)
        {
            if (m_dropdown != null)
            {
                m_dropdown.SetValueWithoutNotify(value);
            }
        }
    }
}
