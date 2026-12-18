using System.IO;
using NUnit.Framework;
using UnityEngine;


namespace SOSXR.SettingsManager.Tests
{
    public class SettingTests
    {
        private SettingsStore _previous;
        private string _directory;
        private string _path;


        [SetUp]
        public void SetUp()
        {
            _directory = Path.Combine(Path.GetTempPath(), "SOSXR.SettingsManager.Tests", Path.GetRandomFileName());
            _path = Path.Combine(_directory, "settings.json");
            _previous = SettingsStore.Default;
            SettingsStore.Default = new SettingsStore(_path);
        }


        [TearDown]
        public void TearDown()
        {
            SettingsStore.Default = _previous;

            if (Directory.Exists(_directory))
            {
                Directory.Delete(_directory, true);
            }
        }


        private static T Create<T>(string key) where T : Setting
        {
            var setting = ScriptableObject.CreateInstance<T>();
            setting.name = key;

            return setting;
        }


        [Test]
        public void Value_NothingStored_IsDefault()
        {
            var setting = Create<FloatSetting>("volume");
            setting.Configure(0f, 1f, 0.8f);

            Assert.That(setting.Value, Is.EqualTo(0.8f));
        }


        [Test]
        public void SetValue_StoresAndRaisesChanged()
        {
            var setting = Create<FloatSetting>("volume");
            setting.Configure(0f, 1f, 1f);
            var raised = 0f;
            setting.Changed += v => raised = v;

            setting.Value = 0.25f;

            Assert.That(raised, Is.EqualTo(0.25f));
            Assert.That(SettingsStore.Default.TryGet("volume", out var stored), Is.True);
            Assert.That(stored, Is.EqualTo("0.25"));
        }


        [Test]
        public void SetValue_Unchanged_DoesNotRaiseChanged()
        {
            var setting = Create<BoolSetting>("vignette");
            setting.Configure(true);
            var count = 0;
            setting.Changed += _ => count++;

            setting.Value = true;

            Assert.That(count, Is.EqualTo(0));
        }


        [Test]
        public void FloatSetting_ClampsAndSteps()
        {
            var setting = Create<FloatSetting>("scale");
            setting.Configure(0.5f, 2f, 1f, 0.25f);

            setting.Value = 5f;
            Assert.That(setting.Value, Is.EqualTo(2f));

            setting.Value = 1.1f;
            Assert.That(setting.Value, Is.EqualTo(1f).Within(1e-5f));
        }


        [Test]
        public void Value_ReloadedAfterSave_SurvivesNewStore()
        {
            var setting = Create<IntSetting>("fov");
            setting.Configure(0, 120, 90);
            setting.Value = 100;
            SettingsStore.Default.Save();

            SettingsStore.Default = new SettingsStore(_path);

            Assert.That(setting.Value, Is.EqualTo(100));
        }


        [Test]
        public void Value_UnparsableStoredValue_FallsBackToDefault()
        {
            SettingsStore.Default.Set("fov", "not a number");
            var setting = Create<IntSetting>("fov");
            setting.Configure(0, 120, 90);

            Assert.That(setting.Value, Is.EqualTo(90));
        }


        [Test]
        public void ResetToDefault_RemovesStoredValue()
        {
            var setting = Create<BoolSetting>("subtitles");
            setting.Configure(false);
            setting.Value = true;

            setting.ResetToDefault();

            Assert.That(setting.Value, Is.False);
            Assert.That(SettingsStore.Default.HasKey("subtitles"), Is.False);
        }


        [Test]
        public void ChoiceSetting_StepWrapsAndClamps()
        {
            var setting = Create<ChoiceSetting>("difficulty");
            setting.Configure(new[] {"Easy", "Normal", "Hard"}, 0);

            setting.Step(-1, true);
            Assert.That(setting.CurrentOption, Is.EqualTo("Hard"));

            setting.Step(1, false);
            Assert.That(setting.Value, Is.EqualTo(2));

            setting.Value = 99;
            Assert.That(setting.Value, Is.EqualTo(2));
        }


        [Test]
        public void FloatSetting_StoresWithInvariantCulture()
        {
            var culture = System.Threading.Thread.CurrentThread.CurrentCulture;

            try
            {
                System.Threading.Thread.CurrentThread.CurrentCulture = new System.Globalization.CultureInfo("nl-NL");
                var setting = Create<FloatSetting>("volume");
                setting.Configure(0f, 1f, 1f);

                setting.Value = 0.5f;

                Assert.That(SettingsStore.Default.TryGet("volume", out var stored) && stored == "0.5", Is.True);
            }
            finally
            {
                System.Threading.Thread.CurrentThread.CurrentCulture = culture;
            }
        }


        [Test]
        public void SavedFile_ReloadedLikeANewPlaySession_RestoresAllValues()
        {
            var volume = Create<FloatSetting>("volume");
            volume.Configure(0f, 1f, 1f);
            var quality = Create<ChoiceSetting>("quality");
            quality.Configure(new[] {"Low", "High"}, 1);
            var vignette = Create<BoolSetting>("vignette");
            vignette.Configure(true);

            volume.Value = 0.3f;
            quality.Value = 0;
            vignette.Value = false;
            Assert.That(SettingsStore.Default.Save(), Is.True);

            // What SubsystemRegistration does at the start of the next Play session.
            SettingsStore.ReloadDefault();
            SettingsStore.Default = new SettingsStore(_path);

            Assert.That(volume.Value, Is.EqualTo(0.3f));
            Assert.That(quality.Value, Is.EqualTo(0));
            Assert.That(vignette.Value, Is.False);
        }


        [Test]
        public void AudioMixerVolume_LinearToDecibels()
        {
            Assert.That(AudioMixerVolumeSetting.LinearToDecibels(1f), Is.EqualTo(0f).Within(1e-4f));
            Assert.That(AudioMixerVolumeSetting.LinearToDecibels(0.5f), Is.EqualTo(-6.0206f).Within(1e-3f));
            Assert.That(AudioMixerVolumeSetting.LinearToDecibels(0f), Is.EqualTo(AudioMixerVolumeSetting.MinDecibels));
        }
    }
}
