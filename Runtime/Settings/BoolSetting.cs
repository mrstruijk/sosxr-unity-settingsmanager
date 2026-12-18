using UnityEngine;


namespace SOSXR.SettingsManager
{
    [CreateAssetMenu(fileName = "BoolSetting", menuName = PackageConstants.CreateMenuRoot + "Bool Setting", order = 22)]
    public class BoolSetting : Setting<bool>
    {
        public void Toggle()
        {
            Value = !Value;
        }


        protected override string Serialize(bool value)
        {
            return value ? "1" : "0";
        }


        protected override bool TryDeserialize(string text, out bool value)
        {
            switch (text)
            {
                case "1":
                case "true":
                case "True":
                    value = true;

                    return true;
                case "0":
                case "false":
                case "False":
                    value = false;

                    return true;
                default:
                    value = false;

                    return false;
            }
        }


        internal void Configure(bool defaultValue)
        {
            SetDefaultValue(defaultValue);
        }
    }
}
