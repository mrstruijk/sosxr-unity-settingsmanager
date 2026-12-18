using System;
using System.Collections.Generic;
using UnityEngine;


namespace SOSXR.SettingsManager
{
    /// <summary>
    ///     A named volume group, such as Music, UI, Voice, or a single character like Barry. The asset is the tag: name it
    ///     what you like, put a <see cref="TaggedAudioSource" /> on each AudioSource that belongs to it, and give it one
    ///     slider. The value is a 0–1 gain.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         Give a tag a <see cref="Group" /> to make it a member of that group (Barry and Avasarala in Voice). A
    ///         member follows its group: setting the group sets every member to the group's value. A member can then be
    ///         set on its own; it keeps that value until the group is set again or the member is reset.
    ///     </para>
    ///     <para>
    ///         A member's value is its real gain, not a factor on the group: Voice at 0.5 and Avasarala at 0.75 plays
    ///         Avasarala at 0.75. Tags are assets rather than strings, so a typo cannot create a group with no slider.
    ///     </para>
    /// </remarks>
    [CreateAssetMenu(fileName = "AudioVolumeTag", menuName = PackageConstants.CreateMenuRoot + "Audio Volume Tag", order = 29)]
    public class AudioVolumeTag : FloatSetting
    {
        [Tooltip("Optional. The group this tag belongs to, such as Voice for a character. Setting the group sets this tag to the same value; this tag can then be set on its own.")]
        [SerializeField] private AudioVolumeTag m_group;

        [NonSerialized] private AudioVolumeTag _subscribedGroup;
        [NonSerialized] private readonly List<AudioVolumeTag> _members = new();

        public AudioVolumeTag Group => m_group;

        /// <summary>
        ///     Tags whose <see cref="Group" /> is this tag, among the tag assets that are loaded. In a build, a tag is loaded
        ///     when a scene, prefab or <see cref="SettingsCollection" /> in use references it.
        /// </summary>
        public IReadOnlyList<AudioVolumeTag> Members => _members;

        /// <summary>Number of groups above this tag: 0 for a tag without a group, 1 for a member of a top-level group.</summary>
        public int Depth
        {
            get
            {
                var depth = 0;

                for (var group = m_group; group != null && depth < MaxDepth; group = group.m_group)
                {
                    depth++;
                }

                return depth;
            }
        }

        /// <summary>Raised when a member joins or leaves this group.</summary>
        public event Action MembersChanged;

        /// <summary>A member without a value of its own takes its group's value.</summary>
        public override float DefaultValue => m_group != null ? m_group.Value : base.DefaultValue;

        /// <summary>True when this member was set on its own and no longer follows its group.</summary>
        public bool IsOverridingGroup => m_group != null && SettingsStore.Default.HasKey(Key);


        /// <summary>True when <paramref name="other" /> is this tag's group, or its group's group, and so on.</summary>
        public bool IsInGroup(AudioVolumeTag other)
        {
            var depth = 0;

            for (var group = m_group; group != null && depth < MaxDepth; group = group.m_group, depth++)
            {
                if (group == other)
                {
                    return true;
                }
            }

            return false;
        }


        private const int MaxDepth = 16;


        private void Reset()
        {
            Configure(0f, 1f, 1f);
        }


        private void OnEnable()
        {
            SubscribeToGroup();
        }


        private void OnDisable()
        {
            UnsubscribeFromGroup();
        }


        protected override void OnValidate()
        {
            base.OnValidate();

            if (m_group == this || (m_group != null && m_group.IsInGroup(this)))
            {
                Debug.LogWarning($"{name}: group '{m_group.name}' would make a loop. Group cleared.", this);
                m_group = null;
            }

            SubscribeToGroup();
        }


        internal void SetGroup(AudioVolumeTag group)
        {
            m_group = group;
            SubscribeToGroup();
        }


        private void SubscribeToGroup()
        {
            if (_subscribedGroup == m_group)
            {
                return;
            }

            UnsubscribeFromGroup();

            if (m_group != null)
            {
                m_group.Changed += HandleGroupChanged;
                _subscribedGroup = m_group;

                if (!m_group._members.Contains(this))
                {
                    m_group._members.Add(this);
                    m_group.MembersChanged?.Invoke();
                }
            }
        }


        private void UnsubscribeFromGroup()
        {
            if (_subscribedGroup != null)
            {
                _subscribedGroup.Changed -= HandleGroupChanged;

                if (_subscribedGroup._members.Remove(this))
                {
                    _subscribedGroup.MembersChanged?.Invoke();
                }

                _subscribedGroup = null;
            }
        }


        private void HandleGroupChanged(float _)
        {
            // Setting the group pulls every member along: drop this member's own value and follow the group again.
            ResetToDefault();
        }
    }
}
