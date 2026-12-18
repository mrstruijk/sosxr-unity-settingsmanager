using System;
using UnityEngine;
using UnityEngine.InputSystem;


namespace SOSXR.SettingsManager
{
    /// <summary>
    ///     Stores the binding overrides of an <see cref="InputActionAsset" /> (the rebinds the player made) and applies them
    ///     to that asset. The value is the Input System's own overrides JSON. Works for keyboard, gamepad and XR
    ///     controller bindings alike.
    /// </summary>
    /// <remarks>
    ///     Overrides apply to this asset. Components that use the asset directly (XR Interaction Toolkit's
    ///     InputActionReferences, a single PlayerInput) see them. A second PlayerInput works on a copy of the asset and does
    ///     not.
    /// </remarks>
    [CreateAssetMenu(fileName = "KeyBindingsSetting", menuName = PackageConstants.CreateMenuRoot + "Key Bindings Setting", order = 50)]
    public class KeyBindingsSetting : Setting<string>
    {
        [SerializeField] private InputActionAsset m_actions;

        [NonSerialized] private int _appliedGeneration = -1;

        public InputActionAsset Actions => m_actions;


        /// <summary>
        ///     Applies the stored overrides to the asset if that has not happened since the settings were loaded. Call it
        ///     before reading bindings, for example from OnEnable, which runs before <see cref="SettingsController" />
        ///     applies all settings in Start.
        /// </summary>
        public void EnsureApplied()
        {
            if (_appliedGeneration != SettingsStore.Generation)
            {
                ApplyCurrent();
            }
        }


        /// <summary>Stores the asset's current overrides, for example after an interactive rebind.</summary>
        public void CaptureOverrides()
        {
            if (m_actions != null)
            {
                Value = m_actions.SaveBindingOverridesAsJson();
            }
        }


        /// <summary>Removes the override of one binding and stores the result.</summary>
        public void ResetBinding(InputAction action, int bindingIndex)
        {
            if (action == null)
            {
                return;
            }

            action.RemoveBindingOverride(bindingIndex);
            CaptureOverrides();
        }


        protected override void Apply()
        {
            if (m_actions == null)
            {
                return;
            }

            _appliedGeneration = SettingsStore.Generation;

            if (string.IsNullOrEmpty(Value))
            {
                m_actions.RemoveAllBindingOverrides();
            }
            else
            {
                m_actions.LoadBindingOverridesFromJson(Value);
            }
        }


        protected override string Serialize(string value)
        {
            return value ?? string.Empty;
        }


        protected override bool TryDeserialize(string text, out string value)
        {
            value = text ?? string.Empty;

            return true;
        }


        protected override string Sanitize(string value)
        {
            return value ?? string.Empty;
        }


        internal void Configure(InputActionAsset actions)
        {
            m_actions = actions;
            SetDefaultValue(string.Empty);
        }
    }
}
