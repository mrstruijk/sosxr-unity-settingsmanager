using System.Collections.Generic;
using System.Globalization;
using UnityEngine;


namespace SOSXR.SettingsManager
{
    /// <summary>One option out of a list. The value is the option index.</summary>
    [CreateAssetMenu(fileName = "ChoiceSetting", menuName = PackageConstants.CreateMenuRoot + "Choice Setting", order = 23)]
    public class ChoiceSetting : Setting<int>
    {
        [SerializeField] private List<string> m_options = new() {"Low", "Medium", "High"};

        public virtual IReadOnlyList<string> Options => m_options;

        public string CurrentOption
        {
            get
            {
                var options = Options;
                var index = Value;

                return index >= 0 && index < options.Count ? options[index] : string.Empty;
            }
        }


        /// <summary>Moves <paramref name="delta" /> options forward or back.</summary>
        public void Step(int delta, bool wrap)
        {
            var count = Options.Count;

            if (count == 0)
            {
                return;
            }

            var index = Value + delta;
            Value = wrap ? (index % count + count) % count : Mathf.Clamp(index, 0, count - 1);
        }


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
            var count = Options.Count;

            return count == 0 ? 0 : Mathf.Clamp(value, 0, count - 1);
        }


        internal void Configure(IEnumerable<string> options, int defaultValue)
        {
            m_options = new List<string>(options);
            SetDefaultValue(defaultValue);
        }
    }
}
