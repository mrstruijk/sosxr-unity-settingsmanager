using UnityEngine;
using UnityEngine.Audio;


namespace SOSXR.SettingsManager
{
    /// <summary>
    ///     A 0–1 volume that drives an exposed AudioMixer parameter in decibels. Expose the group's Volume in the mixer
    ///     (right-click it, Expose to script) and enter the exposed name here.
    /// </summary>
    [CreateAssetMenu(fileName = "VolumeSetting", menuName = PackageConstants.CreateMenuRoot + "Audio Mixer Volume Setting", order = 30)]
    public class AudioMixerVolumeSetting : FloatSetting
    {
        public const float MinDecibels = -80f;

        [SerializeField] private AudioMixer m_mixer;
        [SerializeField] private string m_exposedParameter = "MasterVolume";

        public AudioMixer Mixer => m_mixer;
        public string ExposedParameter => m_exposedParameter;


        /// <summary>Converts a linear 0–1 gain to decibels, the unit mixer volumes use.</summary>
        public static float LinearToDecibels(float linear)
        {
            return linear <= 0.0001f ? MinDecibels : Mathf.Max(MinDecibels, Mathf.Log10(linear) * 20f);
        }


        protected override void Apply()
        {
            if (m_mixer == null || string.IsNullOrEmpty(m_exposedParameter))
            {
                return;
            }

            // AudioMixer.SetFloat is ignored when called from Awake; SettingsController applies at Start.
            if (!m_mixer.SetFloat(m_exposedParameter, LinearToDecibels(Value)))
            {
                Debug.LogWarning($"[SettingsManager] '{m_mixer.name}' has no exposed parameter '{m_exposedParameter}'.", this);
            }
        }


        private void Reset()
        {
            Configure(0f, 1f, 1f);
        }
    }
}
