using UnityEngine;
using UnityEngine.UI;


namespace SOSXR.SettingsManager.UI
{
    /// <summary>Resets the settings of a collection, or one setting, when the button is clicked.</summary>
    [AddComponentMenu("SOSXR/Settings/UI/Reset Settings Button")]
    [RequireComponent(typeof(Button))]
    public class ResetSettingsButton : MonoBehaviour
    {
        [Tooltip("Resets every setting in this collection. Leave empty to reset only the setting below.")]
        [SerializeField] private SettingsCollection m_collection;
        [SerializeField] private Setting m_setting;

        private Button _button;


        private void Awake()
        {
            _button = GetComponent<Button>();
        }


        private void OnEnable()
        {
            _button.onClick.AddListener(ResetSettings);
        }


        private void OnDisable()
        {
            _button.onClick.RemoveListener(ResetSettings);
        }


        public void ResetSettings()
        {
            if (m_collection != null)
            {
                m_collection.ResetAllToDefault();
            }
            else if (m_setting != null)
            {
                m_setting.ResetToDefault();
            }
        }
    }
}
