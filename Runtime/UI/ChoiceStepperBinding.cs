using TMPro;
using UnityEngine;
using UnityEngine.UI;


namespace SOSXR.SettingsManager.UI
{
    /// <summary>
    ///     Previous/next buttons and a label for a <see cref="ChoiceSetting" />. Preferred over a dropdown in VR: two large
    ///     buttons are easier to hit with a ray than a pop-up list, and nothing opens outside the panel.
    /// </summary>
    [AddComponentMenu("SOSXR/Settings/UI/Choice Stepper Binding")]
    public class ChoiceStepperBinding : SettingBindingBase<ChoiceSetting, int>
    {
        [SerializeField] private Button m_previousButton;
        [SerializeField] private Button m_nextButton;
        [SerializeField] private TMP_Text m_valueLabel;
        [Tooltip("Go from the last option to the first, and back.")]
        [SerializeField] private bool m_wrap;


        protected override void Subscribe()
        {
            if (m_previousButton != null)
            {
                m_previousButton.onClick.AddListener(Previous);
            }

            if (m_nextButton != null)
            {
                m_nextButton.onClick.AddListener(Next);
            }
        }


        protected override void Unsubscribe()
        {
            if (m_previousButton != null)
            {
                m_previousButton.onClick.RemoveListener(Previous);
            }

            if (m_nextButton != null)
            {
                m_nextButton.onClick.RemoveListener(Next);
            }
        }


        public void Previous()
        {
            if (Setting != null)
            {
                Setting.Step(-1, m_wrap);
            }
        }


        public void Next()
        {
            if (Setting != null)
            {
                Setting.Step(1, m_wrap);
            }
        }


        protected override void Refresh(int value)
        {
            if (m_valueLabel != null)
            {
                m_valueLabel.text = Setting.CurrentOption;
            }

            if (m_wrap)
            {
                return;
            }

            var count = Setting.Options.Count;

            if (m_previousButton != null)
            {
                m_previousButton.interactable = value > 0;
            }

            if (m_nextButton != null)
            {
                m_nextButton.interactable = value < count - 1;
            }
        }
    }
}
