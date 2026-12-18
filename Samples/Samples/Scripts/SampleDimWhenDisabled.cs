using UnityEngine;
using UnityEngine.UI;


namespace SOSXR.SettingsManager.Samples
{
    /// <summary>
    ///     Sample only: fades a whole control (frame, text and icon) while its Selectable is not interactable. A Button's
    ///     own colour tint only reaches its target graphic, so the label of a disabled button would otherwise look active.
    /// </summary>
    [RequireComponent(typeof(CanvasGroup))]
    public class SampleDimWhenDisabled : MonoBehaviour
    {
        [SerializeField] private Selectable m_selectable;
        [SerializeField] [Range(0f, 1f)] private float m_disabledAlpha = 0.35f;

        private CanvasGroup _group;


        private void Reset()
        {
            m_selectable = GetComponent<Selectable>();
        }


        private void Awake()
        {
            _group = GetComponent<CanvasGroup>();

            if (m_selectable == null)
            {
                m_selectable = GetComponent<Selectable>();
            }
        }


        private void LateUpdate()
        {
            if (m_selectable != null)
            {
                _group.alpha = m_selectable.IsInteractable() ? 1f : m_disabledAlpha;
            }
        }
    }
}
