using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.UI;


namespace SOSXR.SettingsManager.UI
{
    /// <summary>Binds a Slider to a <see cref="FloatSetting" />, such as a volume.</summary>
    [AddComponentMenu("SOSXR/Settings/UI/Slider Setting Binding")]
    public class SliderSettingBinding : SettingBindingBase<FloatSetting, float>
    {
        [SerializeField] private Slider m_slider;
        [Tooltip("Optional. Shows the value.")]
        [SerializeField] private TMP_Text m_valueLabel;
        [Tooltip("Show 0–1 as 0–100%.")]
        [SerializeField] private bool m_showAsPercentage = true;
        [SerializeField] private string m_valueFormat = "0.##";


        private void Reset()
        {
            m_slider = GetComponentInChildren<Slider>();
        }


        protected override void Subscribe()
        {
            if (m_slider == null)
            {
                return;
            }

            if (Setting.Max > Setting.Min)
            {
                m_slider.minValue = Setting.Min;
                m_slider.maxValue = Setting.Max;
            }

            m_slider.onValueChanged.AddListener(SetSettingValue);
        }


        protected override void Unsubscribe()
        {
            if (m_slider != null)
            {
                m_slider.onValueChanged.RemoveListener(SetSettingValue);
            }
        }


        protected override void Refresh(float value)
        {
            if (m_slider != null)
            {
                m_slider.SetValueWithoutNotify(value);
            }

            if (m_valueLabel != null)
            {
                m_valueLabel.text = m_showAsPercentage
                    ? Mathf.RoundToInt(value * 100f).ToString(CultureInfo.InvariantCulture) + "%"
                    : value.ToString(m_valueFormat, CultureInfo.InvariantCulture);
            }
        }
    }
}
