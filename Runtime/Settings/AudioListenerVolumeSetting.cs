using UnityEngine;


namespace SOSXR.SettingsManager
{
    /// <summary>A 0–1 master volume that sets <see cref="AudioListener.volume" />. Needs no AudioMixer.</summary>
    [CreateAssetMenu(fileName = "MasterVolumeSetting", menuName = PackageConstants.CreateMenuRoot + "Audio Listener Volume Setting", order = 31)]
    public class AudioListenerVolumeSetting : FloatSetting
    {
        protected override void Apply()
        {
            AudioListener.volume = Value;
        }


        private void Reset()
        {
            Configure(0f, 1f, 1f);
        }
    }
}
