using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using SOSXR.SettingsManager.UI;
using UnityEngine;


namespace SOSXR.SettingsManager.Tests
{
    public class AudioVolumeTagRowTests
    {
        private SettingsStore _previous;
        private string _directory;
        private readonly List<Object> _created = new();


        [SetUp]
        public void SetUp()
        {
            _directory = Path.Combine(Path.GetTempPath(), "SOSXR.SettingsManager.Tests", Path.GetRandomFileName());
            _previous = SettingsStore.Default;
            SettingsStore.Default = new SettingsStore(Path.Combine(_directory, "settings.json"));
        }


        [TearDown]
        public void TearDown()
        {
            foreach (var obj in _created)
            {
                Object.DestroyImmediate(obj);
            }

            _created.Clear();
            SettingsStore.Default = _previous;

            if (Directory.Exists(_directory))
            {
                Directory.Delete(_directory, true);
            }
        }


        private AudioVolumeTag Tag(string key, AudioVolumeTag group = null)
        {
            var tag = ScriptableObject.CreateInstance<AudioVolumeTag>();
            tag.name = key;
            tag.Configure(0f, 1f, 1f);
            tag.SetGroup(group);
            _created.Add(tag);

            return tag;
        }


        private AudioVolumeTagRow Row(AudioVolumeTag tag)
        {
            var go = new GameObject(tag.name + " Row");
            _created.Add(go);
            var row = go.AddComponent<AudioVolumeTagRow>();
            row.SetTag(tag);

            return row;
        }


        [Test]
        public void Group_ListsMembers_AndMembersKnowTheirDepth()
        {
            var voice = Tag("voice");
            var barry = Tag("barry", voice);
            var avasarala = Tag("avasarala", voice);

            Assert.That(voice.Members, Is.EquivalentTo(new[] {barry, avasarala}));
            Assert.That(voice.Depth, Is.EqualTo(0));
            Assert.That(barry.Depth, Is.EqualTo(1));

            barry.SetGroup(null);

            Assert.That(voice.Members, Is.EquivalentTo(new[] {avasarala}));
        }


        [Test]
        public void Sorter_PutsMembersRightAfterTheirGroup()
        {
            var music = Tag("music");
            var voice = Tag("voice");
            var barry = Tag("barry", voice);
            var avasarala = Tag("avasarala", voice);
            var rows = new List<AudioVolumeTagRow> {Row(barry), Row(music), Row(voice), Row(avasarala)};

            var ordered = AudioVolumeTagRowSorter.Order(rows);

            Assert.That(ordered.ConvertAll(r => r.Tag), Is.EqualTo(new[] {music, voice, barry, avasarala}));
        }


        [Test]
        public void Sorter_MemberWithoutGroupRow_StaysARoot()
        {
            var voice = Tag("voice");
            var barry = Tag("barry", voice);
            var music = Tag("music");
            var rows = new List<AudioVolumeTagRow> {Row(barry), Row(music)};

            var ordered = AudioVolumeTagRowSorter.Order(rows);

            Assert.That(ordered.ConvertAll(r => r.Tag), Is.EqualTo(new[] {barry, music}));
        }
    }
}
