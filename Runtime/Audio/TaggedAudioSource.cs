using System.Collections.Generic;
using UnityEngine;


namespace SOSXR.SettingsManager
{
    /// <summary>
    ///     Scales an AudioSource's volume by one or more <see cref="AudioVolumeTag" />s. Set the volume you want at full
    ///     settings in <c>Base Volume</c>, not on the AudioSource: this component owns <see cref="AudioSource.volume" />.
    ///     Tag a character's source with the character's tag (Avasarala); its group (Voice) reaches it through that tag.
    /// </summary>
    [AddComponentMenu("SOSXR/Settings/Tagged Audio Source")]
    [RequireComponent(typeof(AudioSource))]
    [DisallowMultipleComponent]
    public class TaggedAudioSource : MonoBehaviour
    {
        [SerializeField] private List<AudioVolumeTag> m_tags = new();
        [Tooltip("Volume of the source when every tag is at 1.")]
        [SerializeField] [Range(0f, 1f)] private float m_baseVolume = 1f;

        private AudioSource _source;

        public IReadOnlyList<AudioVolumeTag> Tags => m_tags;

        public float BaseVolume
        {
            get => m_baseVolume;
            set
            {
                m_baseVolume = Mathf.Clamp01(value);
                Apply();
            }
        }

        private AudioSource Source => _source != null ? _source : _source = GetComponent<AudioSource>();


        /// <summary>
        ///     Base volume times the value of every tag. Missing tags count as 1. A tag that is the group of another tag
        ///     on the same source is skipped, because the member's value already is the real gain: a source tagged Voice
        ///     and Avasarala plays at Avasarala's value.
        /// </summary>
        public static float ComputeVolume(float baseVolume, IReadOnlyList<AudioVolumeTag> tags)
        {
            var volume = baseVolume;

            for (var i = 0; i < tags.Count; i++)
            {
                var tag = tags[i];

                if (tag == null || IsGroupOfAnother(tag, tags))
                {
                    continue;
                }

                volume *= tag.Value;
            }

            return Mathf.Clamp01(volume);
        }


        private static bool IsGroupOfAnother(AudioVolumeTag tag, IReadOnlyList<AudioVolumeTag> tags)
        {
            for (var i = 0; i < tags.Count; i++)
            {
                if (tags[i] != null && tags[i] != tag && tags[i].IsInGroup(tag))
                {
                    return true;
                }
            }

            return false;
        }


        private void Reset()
        {
            // Start from whatever volume the source was set up with.
            m_baseVolume = GetComponent<AudioSource>().volume;
        }


        private void Awake()
        {
            _source = GetComponent<AudioSource>();
        }


        private void OnEnable()
        {
            foreach (var tag in m_tags)
            {
                if (tag != null)
                {
                    tag.Changed += HandleTagChanged;
                }
            }

            Apply();
        }


        private void OnDisable()
        {
            foreach (var tag in m_tags)
            {
                if (tag != null)
                {
                    tag.Changed -= HandleTagChanged;
                }
            }
        }


        private void OnValidate()
        {
            if (Application.isPlaying && isActiveAndEnabled)
            {
                Apply();
            }
        }


        /// <summary>Writes the computed volume to the AudioSource.</summary>
        public void Apply()
        {
            Source.volume = ComputeVolume(m_baseVolume, m_tags);
        }


        public bool HasTag(AudioVolumeTag tag)
        {
            return m_tags.Contains(tag);
        }


        internal void Configure(float baseVolume, params AudioVolumeTag[] tags)
        {
            m_baseVolume = baseVolume;
            m_tags = new List<AudioVolumeTag>(tags);
        }


        private void HandleTagChanged(float _)
        {
            Apply();
        }
    }
}
