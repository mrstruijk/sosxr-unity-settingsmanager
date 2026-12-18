using System.Globalization;
using UnityEngine;


namespace SOSXR.SettingsManager
{
    [CreateAssetMenu(fileName = "IntSetting", menuName = PackageConstants.CreateMenuRoot + "Int Setting", order = 21)]
    public class IntSetting : Setting<int>
    {
        [SerializeField] private int m_min;
        [SerializeField] private int m_max = 10;

        public int Min => m_min;
        public int Max => m_max;


        protected override string Serialize(int value)
        {
            return value.ToString(CultureInfo.InvariantCulture);
        }


        protected override bool TryDeserialize(string text, out int value)
        {
            return int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out value);
        }


        protected override int Sanitize(int value)
        {
            return m_max > m_min ? Mathf.Clamp(value, m_min, m_max) : value;
        }


        internal void Configure(int min, int max, int defaultValue)
        {
            m_min = min;
            m_max = max;
            SetDefaultValue(defaultValue);
        }
    }
}
