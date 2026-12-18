using System;
using System.Collections.Generic;
using UnityEngine;


namespace SOSXR.SettingsManager
{
    /// <summary>A setting holding one value of type <typeparamref name="T" />.</summary>
    public abstract class Setting<T> : Setting
    {
        [SerializeField] private T m_defaultValue;

        [NonSerialized] private T _value;
        [NonSerialized] private int _loadedGeneration = -1;

        public virtual T DefaultValue => m_defaultValue;

        /// <summary>The current value. Setting it stores it, applies it and raises <see cref="Changed" />.</summary>
        public T Value
        {
            get
            {
                EnsureLoaded();

                return _value;
            }
            set => SetValue(value);
        }

        public override string SerializedValue => Serialize(Value);

        /// <summary>Raised after the value changed, with the new value.</summary>
        public event Action<T> Changed;


        public void SetValue(T value)
        {
            SetValueInternal(value, true);
        }


        public override void ResetToDefault()
        {
            EnsureLoaded();
            SettingsStore.Default.Remove(Key);
            SetValueInternal(DefaultValue, false);
        }


        public override void ApplyCurrent()
        {
            EnsureLoaded();
            Apply();
        }


        /// <summary>Converts a value for the settings file. Must round-trip through <see cref="TryDeserialize" />.</summary>
        protected abstract string Serialize(T value);


        protected abstract bool TryDeserialize(string text, out T value);


        /// <summary>Override to clamp or fix values before they are stored.</summary>
        protected virtual T Sanitize(T value)
        {
            return value;
        }


        protected void SetDefaultValue(T value)
        {
            m_defaultValue = value;
        }


        private void SetValueInternal(T value, bool persist)
        {
            EnsureLoaded();
            value = Sanitize(value);

            if (persist)
            {
                SettingsStore.Default.Set(Key, Serialize(value));
            }

            if (EqualityComparer<T>.Default.Equals(_value, value))
            {
                return;
            }

            _value = value;
            Apply();
            Changed?.Invoke(value);
            RaiseValueChanged();
        }


        private void EnsureLoaded()
        {
            if (_loadedGeneration == SettingsStore.Generation)
            {
                return;
            }

            var store = SettingsStore.Default;
            _loadedGeneration = SettingsStore.Generation;

            _value = store.TryGet(Key, out var text) && TryDeserialize(text, out var stored)
                ? Sanitize(stored)
                : Sanitize(DefaultValue);
        }
    }
}
