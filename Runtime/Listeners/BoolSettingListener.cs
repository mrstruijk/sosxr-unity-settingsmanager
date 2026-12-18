using UnityEngine;
using UnityEngine.Events;


namespace SOSXR.SettingsManager
{
    /// <summary>Raises the value, and also separate On and Off events for targets that take no argument.</summary>
    [AddComponentMenu("SOSXR/Settings/Bool Setting Listener")]
    public class BoolSettingListener : SettingListener<BoolSetting, bool>
    {
        [SerializeField] private UnityEvent<bool> m_onInvertedValueChanged = new();
        [SerializeField] private UnityEvent m_onTrue = new();
        [SerializeField] private UnityEvent m_onFalse = new();


        protected override void HandleChanged(bool value)
        {
            base.HandleChanged(value);
            m_onInvertedValueChanged.Invoke(!value);
            (value ? m_onTrue : m_onFalse).Invoke();
        }
    }
}
