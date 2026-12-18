using System.IO;
using NUnit.Framework;
using UnityEngine;


namespace SOSXR.SettingsManager.Tests
{
    public class TaggedAudioSourceTests
    {
        private SettingsStore _previous;
        private string _directory;
        private GameObject _go;


        [SetUp]
        public void SetUp()
        {
            _directory = Path.Combine(Path.GetTempPath(), "SOSXR.SettingsManager.Tests", Path.GetRandomFileName());
            _previous = SettingsStore.Default;
            SettingsStore.Default = new SettingsStore(Path.Combine(_directory, "settings.json"));
            _go = new GameObject("Tagged source");
        }


        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_go);
            SettingsStore.Default = _previous;

            if (Directory.Exists(_directory))
            {
                Directory.Delete(_directory, true);
            }
        }


        private static AudioVolumeTag Tag(string key, float value)
        {
            var tag = ScriptableObject.CreateInstance<AudioVolumeTag>();
            tag.name = key;
            tag.Configure(0f, 1f, 1f);
            tag.Value = value;

            return tag;
        }


        [Test]
        public void ComputeVolume_MultipliesBaseByEveryTag()
        {
            var voice = Tag("voice", 0.5f);
            var barry = Tag("barry", 0.5f);

            Assert.That(TaggedAudioSource.ComputeVolume(0.8f, new[] {voice, barry}), Is.EqualTo(0.2f).Within(1e-5f));
        }


        private static AudioVolumeTag Member(string key, AudioVolumeTag group)
        {
            var tag = ScriptableObject.CreateInstance<AudioVolumeTag>();
            tag.name = key;
            tag.Configure(0f, 1f, 1f);
            tag.SetGroup(group);

            return tag;
        }


        [Test]
        public void Member_NotSetOnItsOwn_FollowsGroup()
        {
            var voice = Tag("voice", 0.5f);
            var barry = Member("barry", voice);

            Assert.That(barry.Value, Is.EqualTo(0.5f).Within(1e-5f));
            Assert.That(barry.IsOverridingGroup, Is.False);
        }


        [Test]
        public void SettingGroup_SetsEveryMember_AndMemberCanThenDiffer()
        {
            var voice = Tag("voice", 1f);
            var barry = Member("barry", voice);
            var avasarala = Member("avasarala", voice);

            voice.Value = 0.5f;
            avasarala.Value = 0.75f;

            Assert.That(barry.Value, Is.EqualTo(0.5f).Within(1e-5f));
            Assert.That(avasarala.Value, Is.EqualTo(0.75f).Within(1e-5f));
            Assert.That(avasarala.IsOverridingGroup, Is.True);

            // A source tagged Voice and Avasarala plays at Avasarala's real value, not 0.5 x 0.75.
            Assert.That(TaggedAudioSource.ComputeVolume(1f, new[] {voice, avasarala}), Is.EqualTo(0.75f).Within(1e-5f));
        }


        [Test]
        public void SettingGroupAgain_PullsOverriddenMemberBack()
        {
            var voice = Tag("voice", 0.5f);
            var avasarala = Member("avasarala", voice);
            avasarala.Value = 0.75f;

            voice.Value = 0.3f;

            Assert.That(avasarala.Value, Is.EqualTo(0.3f).Within(1e-5f));
            Assert.That(avasarala.IsOverridingGroup, Is.False);
        }


        [Test]
        public void ResettingMember_FollowsGroupAgain()
        {
            var voice = Tag("voice", 0.5f);
            var avasarala = Member("avasarala", voice);
            avasarala.Value = 0.75f;

            avasarala.ResetToDefault();

            Assert.That(avasarala.Value, Is.EqualTo(0.5f).Within(1e-5f));
        }


        [Test]
        public void MemberSource_UpdatesWhenGroupIsSet()
        {
            var voice = Tag("voice", 1f);
            var barry = Member("barry", voice);
            var source = _go.AddComponent<AudioSource>();
            var tagged = _go.AddComponent<TaggedAudioSource>();
            tagged.Configure(0.8f, barry);

            // OnEnable does not run in EditMode tests, so check the event the source subscribes to, then apply.
            var raised = -1f;
            tagged.Apply(); // as OnEnable does: reads the member's current value (1)
            barry.Changed += value => raised = value;

            voice.Value = 0.5f;
            tagged.Apply();

            Assert.That(raised, Is.EqualTo(0.5f).Within(1e-5f));
            Assert.That(source.volume, Is.EqualTo(0.4f).Within(1e-5f));
        }


        [Test]
        public void ComputeVolume_IgnoresMissingTags()
        {
            Assert.That(TaggedAudioSource.ComputeVolume(0.6f, new AudioVolumeTag[] {null}), Is.EqualTo(0.6f).Within(1e-5f));
        }


        [Test]
        public void Apply_WritesVolumeToAudioSource()
        {
            var music = Tag("music", 0.25f);
            var source = _go.AddComponent<AudioSource>();
            var tagged = _go.AddComponent<TaggedAudioSource>();
            tagged.Configure(1f, music);

            tagged.Apply();

            Assert.That(source.volume, Is.EqualTo(0.25f).Within(1e-5f));
        }


        [Test]
        public void SameTagOnTwoSources_ScalesBoth()
        {
            var voice = Tag("voice", 0.5f);
            var barry = _go.AddComponent<TaggedAudioSource>();
            barry.Configure(1f, voice);
            var otherGo = new GameObject("Avasarala");

            try
            {
                var avasarala = otherGo.AddComponent<TaggedAudioSource>();
                avasarala.Configure(0.6f, voice);

                barry.Apply();
                avasarala.Apply();

                Assert.That(barry.GetComponent<AudioSource>().volume, Is.EqualTo(0.5f).Within(1e-5f));
                Assert.That(avasarala.GetComponent<AudioSource>().volume, Is.EqualTo(0.3f).Within(1e-5f));
            }
            finally
            {
                Object.DestroyImmediate(otherGo);
            }
        }
    }
}
