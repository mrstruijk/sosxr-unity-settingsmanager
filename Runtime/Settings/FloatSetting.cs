using System.Globalization;
using UnityEngine;


namespace SOSXR.SettingsManager
{
    [CreateAssetMenu(fileName = "FloatSetting", menuName = PackageConstants.CreateMenuRoot + "Float Setting", order = 20)]
    public class FloatSetting : Setting<float>
    {
        [SerializeField] private float m_min;
        [SerializeField] private float m_max = 1f;
        [Tooltip("Slider step. 0 means continuous.")]
        [SerializeField] [Min(0f)] private float m_step;

        public float Min => m_min;
        public float Max => m_max;
        public float Step => m_step;


        protected override string Serialize(float value)
        {
            return value.ToString("R", CultureInfo.InvariantCulture);
        }


        protected override bool TryDeserialize(string text, out float value)
        {
            return float.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out value) && !float.IsNaN(value) && !float.IsInfinity(value);
        }


        protected override float Sanitize(float value)
        {
            if (float.IsNaN(value) || float.IsInfinity(value))
            {
                value = base.DefaultValue;
            }

            if (m_step > 0f)
            {
                value = m_min + Mathf.Round((value - m_min) / m_step) * m_step;
            }

            return m_max > m_min ? Mathf.Clamp(value, m_min, m_max) : value;
        }


        internal void Configure(float min, float max, float defaultValue, float step = 0f)
        {
            m_min = min;
            m_max = max;
            m_step = step;
            SetDefaultValue(defaultValue);
        }
    }
}
