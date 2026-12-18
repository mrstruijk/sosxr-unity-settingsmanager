using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;


namespace SOSXR.SettingsManager.UI
{
    /// <summary>
    ///     Shows where an <see cref="AudioVolumeTag" /> sits in its group, from the tag's own data: indents members under
    ///     their group, writes the tag's name with a status line ("follows Voice", "own level", "group of Barry,
    ///     Avasarala"), and offers a button that makes a member follow its group again. Put it on the row of a volume slider.
    /// </summary>
    /// <remarks>
    ///     Leave the slider binding's name label empty when this component writes the name. Add an
    ///     <see cref="AudioVolumeTagRowSorter" /> to the rows' parent to place members right under their group.
    /// </remarks>
    [AddComponentMenu("SOSXR/Settings/UI/Audio Volume Tag Row")]
    [DisallowMultipleComponent]
    public class AudioVolumeTagRow : MonoBehaviour
    {
        [Tooltip("The tag this row shows. Taken from a SliderSettingBinding on this GameObject when empty.")]
        [SerializeField] private AudioVolumeTag m_tag;

        [Header("Indent")]
        [Tooltip("Optional. Its left padding grows by Indent Per Level for each group above the tag.")]
        [SerializeField] private LayoutGroup m_layoutGroup;
        [SerializeField] [Min(0)] private int m_indentPerLevel = 48;

        [Header("Text")]
        [Tooltip("Optional. Gets the tag's name and, below it, the group status.")]
        [SerializeField] private TMP_Text m_nameLabel;
        [SerializeField] private string m_memberPrefix = "└ ";
        [SerializeField] [Range(0.3f, 1f)] private float m_statusSize = 0.6f;
        [SerializeField] private Color m_statusColor = new(0.7f, 0.75f, 0.8f, 1f);
        [SerializeField] private string m_followingFormat = "follows {0}";
        [SerializeField] private string m_overridingFormat = "own level · {0} is {1:0%}";
        [SerializeField] private string m_groupFormat = "group of {0}";

        [Header("Follow group")]
        [Tooltip("Optional. Shown on members only, clickable while the member has its own level. Makes it follow its group again.")]
        [SerializeField] private Button m_followGroupButton;

        private AudioVolumeTag _group;
        private int _basePadding;
        private bool _shownOverriding;
        private readonly StringBuilder _text = new();

        public AudioVolumeTag Tag => m_tag;


        internal void SetTag(AudioVolumeTag tag)
        {
            m_tag = tag;
        }


        private void Reset()
        {
            m_layoutGroup = GetComponent<LayoutGroup>();
        }


        private void Awake()
        {
            if (m_tag == null && TryGetComponent(out SliderSettingBinding binding))
            {
                m_tag = binding.Setting as AudioVolumeTag;
            }

            if (m_layoutGroup != null)
            {
                _basePadding = m_layoutGroup.padding.left;
            }
        }


        private void OnEnable()
        {
            if (m_tag == null)
            {
                return;
            }

            m_tag.Changed += HandleValueChanged;
            m_tag.MembersChanged += Refresh;
            _group = m_tag.Group;

            if (_group != null)
            {
                _group.Changed += HandleValueChanged;
            }

            if (m_followGroupButton != null)
            {
                m_followGroupButton.onClick.AddListener(FollowGroup);
            }

            Refresh();
        }


        private void Start()
        {
            // Start runs after every OnEnable, so this text wins over a binding that also writes the name.
            Refresh();
        }


        private void OnDisable()
        {
            if (m_tag != null)
            {
                m_tag.Changed -= HandleValueChanged;
                m_tag.MembersChanged -= Refresh;
            }

            if (_group != null)
            {
                _group.Changed -= HandleValueChanged;
                _group = null;
            }

            if (m_followGroupButton != null)
            {
                m_followGroupButton.onClick.RemoveListener(FollowGroup);
            }
        }


        private void Update()
        {
            // Setting a member to the value it already has stores it without raising Changed; catch that here.
            if (m_tag != null && m_tag.IsOverridingGroup != _shownOverriding)
            {
                Refresh();
            }
        }


        /// <summary>Drops the member's own level so it follows its group again.</summary>
        public void FollowGroup()
        {
            if (m_tag != null && m_tag.Group != null)
            {
                m_tag.ResetToDefault();
                Refresh();
            }
        }


        public void Refresh()
        {
            if (m_tag == null)
            {
                return;
            }

            var group = m_tag.Group;
            _shownOverriding = m_tag.IsOverridingGroup;

            if (m_layoutGroup != null)
            {
                m_layoutGroup.padding.left = _basePadding + m_tag.Depth * m_indentPerLevel;
                LayoutRebuilder.MarkLayoutForRebuild((RectTransform) transform);
            }

            if (m_followGroupButton != null)
            {
                m_followGroupButton.gameObject.SetActive(group != null);
                m_followGroupButton.interactable = _shownOverriding;
            }

            if (m_nameLabel != null)
            {
                m_nameLabel.text = BuildText(group);
            }
        }


        private string BuildText(AudioVolumeTag group)
        {
            _text.Clear();

            if (group != null)
            {
                _text.Append(m_memberPrefix);
            }

            var isGroup = m_tag.Members.Count > 0;

            if (isGroup)
            {
                _text.Append("<b>").Append(m_tag.DisplayName).Append("</b>");
            }
            else
            {
                _text.Append(m_tag.DisplayName);
            }

            string status = null;

            if (group != null)
            {
                status = _shownOverriding
                    ? string.Format(m_overridingFormat, group.DisplayName, group.Value)
                    : string.Format(m_followingFormat, group.DisplayName);
            }
            else if (isGroup)
            {
                status = string.Format(m_groupFormat, MemberNames());
            }

            if (!string.IsNullOrEmpty(status))
            {
                _text.Append("\n<size=").Append(Mathf.RoundToInt(m_statusSize * 100f)).Append("%><color=#")
                     .Append(ColorUtility.ToHtmlStringRGBA(m_statusColor)).Append('>')
                     .Append(status).Append("</color></size>");
            }

            return _text.ToString();
        }


        private string MemberNames()
        {
            var names = new StringBuilder();

            foreach (var member in m_tag.Members)
            {
                if (names.Length > 0)
                {
                    names.Append(", ");
                }

                names.Append(member.DisplayName);
            }

            return names.ToString();
        }


        private void HandleValueChanged(float _)
        {
            Refresh();
        }
    }
}
