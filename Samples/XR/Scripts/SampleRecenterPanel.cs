using System;
using UnityEngine;
using UnityEngine.InputSystem;


namespace SOSXR.SettingsManager.Samples
{
    /// <summary>
    ///     Sample only: puts the settings panel in front of the player, level and facing them. It does so once shortly
    ///     after start (when the headset reports a pose) and again each time the Recenter action performs. In the XR
    ///     sample that is the left controller's menu button, or C on the keyboard.
    /// </summary>
    public class SampleRecenterPanel : MonoBehaviour
    {
        [Tooltip("The action that brings the panel back in front of the player.")]
        [SerializeField] private InputActionReference m_recenterAction;
        [Tooltip("The player's head: the XR camera.")]
        [SerializeField] private Transform m_head;
        [SerializeField] [Min(0.3f)] private float m_distance = 1.4f;
        [Tooltip("Height of the panel's centre relative to the eyes. Slightly below eye level reads most comfortably.")]
        [SerializeField] private float m_heightOffset = -0.12f;
        [Tooltip("Seconds after start before the first recenter, so the headset pose is known.")]
        [SerializeField] [Min(0f)] private float m_firstRecenterDelay = 0.5f;

        private Action<InputAction.CallbackContext> _onRecenter;


        private void Awake()
        {
            _onRecenter = _ => Recenter();
        }


        private void OnEnable()
        {
            if (m_recenterAction == null || m_recenterAction.action == null)
            {
                return;
            }

            m_recenterAction.action.performed += _onRecenter;

            if (!m_recenterAction.action.enabled)
            {
                m_recenterAction.action.Enable();
            }
        }


        private void Start()
        {
            Invoke(nameof(Recenter), m_firstRecenterDelay);
        }


        private void OnDisable()
        {
            if (m_recenterAction != null && m_recenterAction.action != null)
            {
                m_recenterAction.action.performed -= _onRecenter;
            }
        }


        /// <summary>Moves the panel in front of the head, at the set distance, upright and facing the player.</summary>
        public void Recenter()
        {
            if (m_head == null)
            {
                return;
            }

            var forward = Vector3.ProjectOnPlane(m_head.forward, Vector3.up);

            if (forward.sqrMagnitude < 0.0001f)
            {
                forward = Vector3.ProjectOnPlane(m_head.up, Vector3.up); // looking straight up or down
            }

            forward.Normalize();
            var position = m_head.position + forward * m_distance;
            position.y = m_head.position.y + m_heightOffset;

            // A world-space canvas is read from behind its +Z axis, so it faces the same way as the player.
            transform.SetPositionAndRotation(position, Quaternion.LookRotation(forward, Vector3.up));
        }
    }
}
