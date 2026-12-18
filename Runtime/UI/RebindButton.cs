using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.UI;

namespace SOSXR.SettingsManager.UI
{
    /// <summary>
    ///     Shows one binding of an action and rebinds it interactively when clicked: the next key or button pressed becomes
    ///     the binding. The result is stored through a <see cref="KeyBindingsSetting" />.
    /// </summary>
    /// <remarks>
    ///     On Quest the trigger that clicks this button is a button too. The rebind starts after
    ///     <c>Start Delay</c> and waits for that press to be released, so the click itself is not taken as the new binding.
    /// </remarks>
    [AddComponentMenu("SOSXR/Settings/UI/Rebind Button")]
    public class RebindButton : MonoBehaviour
    {
        [SerializeField]
        private KeyBindingsSetting m_bindings;

        [Tooltip("An action in the KeyBindingsSetting's asset.")]
        [SerializeField]
        private InputActionReference m_action;

        [Tooltip("Index of the binding in the action's binding list. For a composite such as WASD, use the index of a part (Up, Down...), not of the composite.")]
        [SerializeField]
        [Min(0)]
        private int m_bindingIndex;

        [Header("UI")]
        [SerializeField]
        private Button m_rebindButton;

        [Tooltip("Optional. Removes this binding's override.")]
        [SerializeField]
        private Button m_resetButton;

        [Tooltip("Optional. Shows the action name.")]
        [SerializeField]
        private TMP_Text m_actionLabel;

        [SerializeField]
        private TMP_Text m_bindingLabel;

        [SerializeField]
        private string m_waitingText = "Press a button…";

        [Header("Rebinding")]
        [Tooltip("Seconds to wait after the click before listening, so the click's own press is not taken.")]
        [SerializeField]
        [Min(0f)]
        private float m_startDelay = 0.3f;

        [Tooltip("Cancel after this many seconds without input. 0 waits forever. Keep it above 0 on Quest, where there may be no cancel key.")]
        [SerializeField]
        [Min(0f)]
        private float m_timeout = 5f;

        [Tooltip("Control path that cancels the rebind.")]
        [SerializeField]
        private string m_cancelPath = "<Keyboard>/escape";

        [Tooltip("Controls never taken as a binding. XR controllers report tracking and finger-touch as buttons that stay pressed.")]
        [SerializeField]
        private string[] m_excludedControls = { "<TrackedDevice>/isTracked", "<XRController>/*touched", "<XRController>/*Touch", "<XRController>/userPresence" };

        [SerializeField]
        private UnityEvent m_onRebindStarted = new();

        [SerializeField]
        private UnityEvent m_onRebindEnded = new();

        [Header("Binding events")]
        [Tooltip("Enable the action while this component is enabled, so the event below fires even when nothing else enables it.")]
        [SerializeField]
        private bool m_enableAction = true;

        [Tooltip("Raised when this binding (not another binding of the same action) performs the action. Hook up feedback, such as an LED, to check a rebind.")]
        [SerializeField]
        private UnityEvent m_onBindingPerformed = new();

        private const float MaxReleaseWait = 1f;

        private InputActionRebindingExtensions.RebindingOperation _operation;
        private Coroutine _startRoutine;
        private bool _actionWasEnabled;
        private InputAction _listenedAction;
        private bool _enabledActionHere;

        public UnityEvent OnBindingPerformed => m_onBindingPerformed;

        public bool IsRebinding => _operation != null || _startRoutine != null;
        private InputAction Action => m_action != null ? m_action.action : null;

        private void Reset()
        {
            m_rebindButton = GetComponentInChildren<Button>();
        }

        private void OnEnable()
        {
            if (m_rebindButton != null)
            {
                m_rebindButton.onClick.AddListener(StartRebind);
            }

            if (m_resetButton != null)
            {
                m_resetButton.onClick.AddListener(ResetBinding);
            }

            if (m_bindings != null)
            {
                // OnEnable runs before SettingsController applies settings in Start; show the stored binding, not the asset's.
                m_bindings.EnsureApplied();
                m_bindings.Changed += HandleBindingsChanged;
            }

            _listenedAction = Action;

            if (_listenedAction != null)
            {
                _listenedAction.performed += HandlePerformed;

                if (m_enableAction && !_listenedAction.enabled)
                {
                    _listenedAction.Enable();
                    _enabledActionHere = true;
                }
            }

            Refresh();
        }

        private void OnDisable()
        {
            CancelRebind();

            if (m_rebindButton != null)
            {
                m_rebindButton.onClick.RemoveListener(StartRebind);
            }

            if (m_resetButton != null)
            {
                m_resetButton.onClick.RemoveListener(ResetBinding);
            }

            if (m_bindings != null)
            {
                m_bindings.Changed -= HandleBindingsChanged;
            }

            if (_listenedAction != null)
            {
                _listenedAction.performed -= HandlePerformed;

                if (_enabledActionHere)
                {
                    _listenedAction.Disable();
                }

                _listenedAction = null;
                _enabledActionHere = false;
            }
        }


        private void HandlePerformed(InputAction.CallbackContext context)
        {
            // Several bindings can perform one action; only react to the binding this component shows.
            if (context.action.GetBindingIndexForControl(context.control) == m_bindingIndex)
            {
                m_onBindingPerformed.Invoke();
            }
        }

        public void StartRebind()
        {
            var action = Action;

            if (action == null || m_bindings == null || IsRebinding)
            {
                return;
            }

            if (m_bindingIndex >= action.bindings.Count || action.bindings[m_bindingIndex].isComposite)
            {
                Debug.LogError($"[SettingsManager] Binding {m_bindingIndex} of '{action.name}' does not exist or is a composite. Use the index of a composite part.", this);

                return;
            }

            if (m_bindingLabel != null)
            {
                m_bindingLabel.text = m_waitingText;
            }

            m_onRebindStarted.Invoke();
            _startRoutine = StartCoroutine(StartRebindAfterRelease(action));
        }

        public void CancelRebind()
        {
            if (_startRoutine != null)
            {
                StopCoroutine(_startRoutine);
                _startRoutine = null;
                m_onRebindEnded.Invoke();
                Refresh();
            }

            _operation?.Cancel();
        }

        public void ResetBinding()
        {
            if (m_bindings != null)
            {
                m_bindings.ResetBinding(Action, m_bindingIndex);
            }

            Refresh();
        }

        public void Refresh()
        {
            var action = Action;

            if (m_actionLabel != null)
            {
                m_actionLabel.text = action != null ? action.name : string.Empty;
            }

            if (m_bindingLabel != null && !IsRebinding)
            {
                m_bindingLabel.text = action != null && m_bindingIndex < action.bindings.Count ? action.GetBindingDisplayString(m_bindingIndex) : string.Empty;
            }
        }

        private IEnumerator StartRebindAfterRelease(InputAction action)
        {
            if (m_startDelay > 0f)
            {
                yield return new WaitForSecondsRealtime(m_startDelay);
            }

            // Wait until the button that clicked this one is released, but not forever.
            var waitUntil = Time.realtimeSinceStartup + MaxReleaseWait;

            while (AnyButtonHeld() && Time.realtimeSinceStartup < waitUntil)
            {
                yield return null;
            }

            _startRoutine = null;
            _actionWasEnabled = action.enabled;
            action.Disable(); // The Input System refuses to rebind an enabled action.

            _operation = action.PerformInteractiveRebinding(m_bindingIndex).OnComplete(_ => EndRebind(true)).OnCancel(_ => EndRebind(false));

            if (!string.IsNullOrEmpty(m_cancelPath))
            {
                _operation.WithCancelingThrough(m_cancelPath);
            }

            if (m_timeout > 0f)
            {
                _operation.WithTimeout(m_timeout);
            }

            foreach (var path in m_excludedControls)
            {
                if (!string.IsNullOrEmpty(path))
                {
                    _operation.WithControlsExcluding(path);
                }
            }

            _operation.Start();
        }

        private void EndRebind(bool completed)
        {
            var action = Action;
            _operation?.Dispose();
            _operation = null;

            if (action != null && _actionWasEnabled)
            {
                action.Enable();
            }

            if (completed && m_bindings != null)
            {
                m_bindings.CaptureOverrides();
            }

            m_onRebindEnded.Invoke();
            Refresh();
        }

        private void HandleBindingsChanged(string _)
        {
            Refresh();
        }

        private bool AnyButtonHeld()
        {
            foreach (var device in InputSystem.devices)
            {
                foreach (var control in device.allControls)
                {
                    if (control is ButtonControl { isPressed: true, synthetic: false, noisy: false } && !IsExcluded(control))
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        private bool IsExcluded(InputControl control)
        {
            foreach (var path in m_excludedControls)
            {
                if (!string.IsNullOrEmpty(path) && InputControlPath.Matches(path, control))
                {
                    return true;
                }
            }

            return false;
        }
    }
}
