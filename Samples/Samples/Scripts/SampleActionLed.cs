using UnityEngine;
using UnityEngine.UI;


namespace SOSXR.SettingsManager.Samples
{
    /// <summary>
    ///     Sample only: an LED that lights up briefly when <see cref="Flash" /> is called. In the sample, each
    ///     RebindButton's "On Binding Performed" event calls it, so pressing the bound key or button shows the rebind works.
    /// </summary>
    [RequireComponent(typeof(Image))]
    public class SampleActionLed : MonoBehaviour
    {
        [SerializeField] private Color m_offColor = new(0.698f, 0.722f, 0.804f, 0.3f);
        [SerializeField] private Color m_onColor = new(1f, 1f, 1f, 1f);
        [SerializeField] [Min(0.01f)] private float m_flashSeconds = 0.3f;

        private Image _image;
        private float _litUntil;


        private void Awake()
        {
            _image = GetComponent<Image>();
            _image.color = m_offColor;
        }


        private void Update()
        {
            var fade = Mathf.Clamp01((_litUntil - Time.unscaledTime) / m_flashSeconds);
            _image.color = Color.Lerp(m_offColor, m_onColor, fade);
        }


        public void Flash()
        {
            _litUntil = Time.unscaledTime + m_flashSeconds;
        }
    }
}
