using UnityEngine;
using UnityEngine.Events;


namespace SOSXR.SettingsManager
{
    /// <summary>Raises the option index, and the option's label.</summary>
    [AddComponentMenu("SOSXR/Settings/Choice Setting Listener")]
    public class ChoiceSettingListener : SettingListener<ChoiceSetting, int>
    {
        [SerializeField] private UnityEvent<string> m_onOptionChanged = new();

        public UnityEvent<string> OnOptionChanged => m_onOptionChanged;


        protected override void HandleChanged(int value)
        {
            base.HandleChanged(value);
            m_onOptionChanged.Invoke(Setting.CurrentOption);
        }
    }
}
