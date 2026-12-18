using UnityEngine;


namespace SOSXR.SettingsManager.Samples
{
    /// <summary>
    ///     Sample only: plays a short generated tone, so each audio tag can be heard without audio files. Hook
    ///     <see cref="Beep" /> to a button.
    /// </summary>
    [RequireComponent(typeof(AudioSource))]
    public class SampleBeeper : MonoBehaviour
    {
        [SerializeField] private float m_frequency = 440f;
        [SerializeField] [Range(0.05f, 2f)] private float m_duration = 0.35f;

        private AudioSource _source;
        private AudioClip _clip;


        private void Awake()
        {
            _source = GetComponent<AudioSource>();
            _source.playOnAwake = false;

            const int sampleRate = 44100;
            var samples = Mathf.CeilToInt(sampleRate * m_duration);
            var data = new float[samples];

            for (var i = 0; i < samples; i++)
            {
                var t = (float) i / sampleRate;
                var envelope = Mathf.Min(1f, t / 0.01f) * Mathf.Clamp01((m_duration - t) / 0.08f);
                data[i] = Mathf.Sin(2f * Mathf.PI * m_frequency * t) * envelope * 0.5f;
            }

            _clip = AudioClip.Create(name + " tone", samples, 1, sampleRate, false);
            _clip.SetData(data, 0);
        }


        private void OnDestroy()
        {
            if (_clip != null)
            {
                Destroy(_clip);
            }
        }


        public void Beep()
        {
            _source.PlayOneShot(_clip);
        }
    }
}
