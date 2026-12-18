using System.IO;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;


namespace SOSXR.SettingsManager.Tests
{
    public class SettingsStoreTests
    {
        private string _directory;
        private string _path;


        [SetUp]
        public void SetUp()
        {
            _directory = Path.Combine(Path.GetTempPath(), "SOSXR.SettingsManager.Tests", Path.GetRandomFileName());
            _path = Path.Combine(_directory, "settings.json");
        }


        [TearDown]
        public void TearDown()
        {
            if (Directory.Exists(_directory))
            {
                Directory.Delete(_directory, true);
            }
        }


        [Test]
        public void SaveThenLoad_RoundTripsValues()
        {
            var store = new SettingsStore(_path);
            store.Set("volume", "0.5");
            store.Set("name", "with \"quotes\" and ünïcode");

            Assert.That(store.Save(), Is.True);

            var reloaded = new SettingsStore(_path);
            Assert.That(reloaded.TryGet("volume", out var volume), Is.True);
            Assert.That(volume, Is.EqualTo("0.5"));
            Assert.That(reloaded.TryGet("name", out var text), Is.True);
            Assert.That(text, Is.EqualTo("with \"quotes\" and ünïcode"));
        }


        [Test]
        public void Set_SameValue_DoesNotMarkDirty()
        {
            var store = new SettingsStore(_path);
            store.Set("a", "1");
            store.Save();

            store.Set("a", "1");

            Assert.That(store.IsDirty, Is.False);
        }


        [Test]
        public void Save_LeavesNoTempFile()
        {
            var store = new SettingsStore(_path);
            store.Set("a", "1");
            store.Save();
            store.Set("a", "2");
            store.Save();

            Assert.That(File.Exists(_path + ".tmp"), Is.False);
            Assert.That(new SettingsStore(_path).TryGet("a", out var value) && value == "2", Is.True);
        }


        [Test]
        public void Load_OnlyTempFileLeft_RecoversIt()
        {
            var store = new SettingsStore(_path);
            store.Set("a", "1");
            store.Save();
            File.Move(_path, _path + ".tmp");

            var recovered = new SettingsStore(_path);

            Assert.That(recovered.TryGet("a", out var value), Is.True);
            Assert.That(value, Is.EqualTo("1"));
        }


        [Test]
        public void Load_CorruptFile_StartsEmptyAndKeepsCopy()
        {
            Directory.CreateDirectory(_directory);
            File.WriteAllText(_path, "{ this is not json");
            LogAssert.Expect(LogType.Warning, new System.Text.RegularExpressions.Regex("Could not read settings"));

            var store = new SettingsStore(_path);

            Assert.That(store.Count, Is.EqualTo(0));
            Assert.That(File.Exists(_path + ".corrupt"), Is.True);
        }


        [Test]
        public void Remove_MissingKey_ReturnsFalse()
        {
            Assert.That(new SettingsStore(_path).Remove("nope"), Is.False);
        }
    }
}
