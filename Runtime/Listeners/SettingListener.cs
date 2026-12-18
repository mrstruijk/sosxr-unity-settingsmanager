using UnityEngine;
using UnityEngine.Events;


namespace SOSXR.SettingsManager
{
    /// <summary>
    ///     Raises a UnityEvent with the setting's value when it changes, and once when enabled. Wire it to any component
    ///     in the Inspector, such as a light's intensity or a comfort vignette's toggle.
    /// </summary>
    /// <remarks>
    ///     The event lives on this scene component, not on the setting asset, because assets cannot reference scene
    ///     objects. Raising it on enable means listeners get the loaded value at start, without anyone opening the menu.
    /// </remarks>
    public abstract class SettingListener<TSetting, T> : MonoBehaviour where TSetting : Setting<T>
    {
        [SerializeField] private TSetting m_setting;
        [Tooltip("Raise the event with the current value when this component is enabled.")]
        [SerializeField] private bool m_invokeOnEnable = true;
        [SerializeField] private UnityEvent<T> m_onValueChanged = new();

        public TSetting Setting => m_setting;
        public UnityEvent<T> OnValueChanged => m_onValueChanged;


        protected virtual void OnEnable()
        {
            if (m_setting == null)
            {
                Debug.LogWarning($"[SettingsManager] {GetType().Name} on '{name}' has no setting.", this);

                return;
            }

            m_setting.Changed += HandleChanged;

            if (m_invokeOnEnable)
            {
                HandleChanged(m_setting.Value);
            }
        }


        protected virtual void OnDisable()
        {
            if (m_setting != null)
            {
                m_setting.Changed -= HandleChanged;
            }
        }


        protected virtual void HandleChanged(T value)
        {
            m_onValueChanged.Invoke(value);
        }
    }
}
