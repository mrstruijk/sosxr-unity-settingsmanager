using System.IO;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;


namespace SOSXR.SettingsManager.Tests
{
    public class KeyBindingsSettingTests
    {
        private SettingsStore _previous;
        private string _directory;
        private InputActionAsset _asset;
        private KeyBindingsSetting _setting;


        [SetUp]
        public void SetUp()
        {
            _directory = Path.Combine(Path.GetTempPath(), "SOSXR.SettingsManager.Tests", Path.GetRandomFileName());
            _previous = SettingsStore.Default;
            SettingsStore.Default = new SettingsStore(Path.Combine(_directory, "settings.json"));

            _asset = ScriptableObject.CreateInstance<InputActionAsset>();
            var map = _asset.AddActionMap("Player");
            map.AddAction("Jump", InputActionType.Button, "<Keyboard>/space");

            _setting = ScriptableObject.CreateInstance<KeyBindingsSetting>();
            _setting.name = "bindings";
            _setting.Configure(_asset);
        }


        [TearDown]
        public void TearDown()
        {
            SettingsStore.Default = _previous;
            Object.DestroyImmediate(_asset);
            Object.DestroyImmediate(_setting);

            if (Directory.Exists(_directory))
            {
                Directory.Delete(_directory, true);
            }
        }


        [Test]
        public void CaptureOverrides_ThenReload_RestoresOverride()
        {
            var jump = _asset.FindAction("Player/Jump");
            jump.ApplyBindingOverride(0, "<Keyboard>/enter");
            _setting.CaptureOverrides();
            SettingsStore.Default.Save();

            jump.RemoveAllBindingOverrides();
            SettingsStore.Default = new SettingsStore(SettingsStore.Default.FilePath);
            _setting.ApplyCurrent();

            Assert.That(jump.bindings[0].effectivePath, Is.EqualTo("<Keyboard>/enter"));
        }


        [Test]
        public void EnsureApplied_NewSession_LoadsStoredOverrideOnce()
        {
            var jump = _asset.FindAction("Player/Jump");
            jump.ApplyBindingOverride(0, "<Keyboard>/p");
            _setting.CaptureOverrides();
            SettingsStore.Default.Save();

            // Next session: the asset starts without overrides, as after a domain reload.
            jump.RemoveAllBindingOverrides();
            SettingsStore.Default = new SettingsStore(SettingsStore.Default.FilePath);

            _setting.EnsureApplied();
            Assert.That(jump.bindings[0].effectivePath, Is.EqualTo("<Keyboard>/p"));

            // Already applied this session: a manual change is not overwritten by a second call.
            jump.ApplyBindingOverride(0, "<Keyboard>/q");
            _setting.EnsureApplied();
            Assert.That(jump.bindings[0].effectivePath, Is.EqualTo("<Keyboard>/q"));
        }


        [Test]
        public void ResetToDefault_RemovesOverrides()
        {
            var jump = _asset.FindAction("Player/Jump");
            jump.ApplyBindingOverride(0, "<Keyboard>/enter");
            _setting.CaptureOverrides();

            _setting.ResetToDefault();

            Assert.That(jump.bindings[0].effectivePath, Is.EqualTo("<Keyboard>/space"));
        }
    }
}
