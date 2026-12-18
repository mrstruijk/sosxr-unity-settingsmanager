using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;


namespace SOSXR.SettingsManager
{
    /// <summary>
    ///     Key/value store for setting values, saved as one JSON file. The default store lives in
    ///     <see cref="Application.persistentDataPath" />, which is app-private internal storage on Android and Meta Quest:
    ///     no storage permission is needed, and the file survives app updates but not an uninstall.
    /// </summary>
    /// <remarks>
    ///     Values are strings; each <see cref="Setting" /> converts its own value. Writes go to a temporary file first
    ///     and then replace the real file, so a crash during a save leaves the previous file intact.
    ///     Use from the main thread only.
    /// </remarks>
    public sealed class SettingsStore
    {
        public const string DefaultFileName = "settings.json";
        private const int FileFormatVersion = 1;

        private static SettingsStore _default;

        private readonly Dictionary<string, string> _values = new(StringComparer.Ordinal);


        /// <summary>Creates a store backed by the file at <paramref name="filePath" /> and loads it if it exists.</summary>
        public SettingsStore(string filePath)
        {
            if (string.IsNullOrWhiteSpace(filePath))
            {
                throw new ArgumentException("A file path is required.", nameof(filePath));
            }

            FilePath = filePath;
            Load();
        }


        /// <summary>
        ///     The store all settings use. Created on first access, in <c>persistentDataPath/settings.json</c>.
        /// </summary>
        public static SettingsStore Default
        {
            get => _default ??= new SettingsStore(Path.Combine(Application.persistentDataPath, DefaultFileName));
            internal set
            {
                _default = value;
                Generation++;
            }
        }

        /// <summary>
        ///     Increases whenever <see cref="Default" /> is replaced or reloaded. Settings compare it with the generation they
        ///     last loaded from, so they reload after a swap, and at the start of each Play mode session even with domain
        ///     reload disabled.
        /// </summary>
        public static int Generation { get; private set; }

        public string FilePath { get; }

        /// <summary>True when values changed since the last successful <see cref="Save" />.</summary>
        public bool IsDirty { get; private set; }

        /// <summary><see cref="Time.realtimeSinceStartup" /> when the store last became dirty.</summary>
        public float DirtySince { get; private set; }

        public int Count => _values.Count;

        /// <summary>Raised after a successful save.</summary>
        public event Action Saved;


        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            _default = null;
            Generation++;
        }


        /// <summary>Re-reads the default store from disk. Unsaved changes are lost. Settings reload on next access.</summary>
        public static void ReloadDefault()
        {
            _default = null;
            Generation++;
        }


        public bool HasKey(string key)
        {
            return key != null && _values.ContainsKey(key);
        }


        public bool TryGet(string key, out string value)
        {
            if (key == null)
            {
                value = null;

                return false;
            }

            return _values.TryGetValue(key, out value);
        }


        public void Set(string key, string value)
        {
            if (string.IsNullOrEmpty(key))
            {
                throw new ArgumentException("A key is required.", nameof(key));
            }

            if (_values.TryGetValue(key, out var existing) && existing == value)
            {
                return;
            }

            _values[key] = value;
            MarkDirty();
        }


        public bool Remove(string key)
        {
            if (key == null || !_values.Remove(key))
            {
                return false;
            }

            MarkDirty();

            return true;
        }


        public void Clear()
        {
            if (_values.Count == 0)
            {
                return;
            }

            _values.Clear();
            MarkDirty();
        }


        /// <summary>Writes the values to disk if anything changed. Returns false when writing failed.</summary>
        public bool Save()
        {
            if (!IsDirty)
            {
                return true;
            }

            var data = new FileData {version = FileFormatVersion};

            foreach (var pair in _values)
            {
                data.entries.Add(new Entry {key = pair.Key, value = pair.Value});
            }

            var tempPath = FilePath + ".tmp";

            try
            {
                var directory = Path.GetDirectoryName(FilePath);

                if (!string.IsNullOrEmpty(directory))
                {
                    Directory.CreateDirectory(directory);
                }

                File.WriteAllText(tempPath, JsonUtility.ToJson(data, true));

                if (File.Exists(FilePath))
                {
                    File.Delete(FilePath);
                }

                File.Move(tempPath, FilePath);
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
            {
                Debug.LogWarning($"[SettingsManager] Could not save settings to '{FilePath}': {exception.Message}");

                return false;
            }

            IsDirty = false;
            Saved?.Invoke();

            return true;
        }


        private void MarkDirty()
        {
            if (!IsDirty)
            {
                DirtySince = Time.realtimeSinceStartup;
            }

            IsDirty = true;
        }


        private void Load()
        {
            _values.Clear();
            IsDirty = false;

            // A save that was interrupted after deleting the old file leaves only the temporary file.
            var path = File.Exists(FilePath) ? FilePath : FilePath + ".tmp";

            if (!File.Exists(path))
            {
                return;
            }

            try
            {
                var data = JsonUtility.FromJson<FileData>(File.ReadAllText(path));

                if (data?.entries == null)
                {
                    return;
                }

                foreach (var entry in data.entries)
                {
                    if (!string.IsNullOrEmpty(entry.key))
                    {
                        _values[entry.key] = entry.value;
                    }
                }
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or ArgumentException)
            {
                // JsonUtility throws ArgumentException on malformed JSON. Keep the bad file for inspection and use defaults.
                Debug.LogWarning($"[SettingsManager] Could not read settings from '{path}', using defaults: {exception.Message}");
                TryMoveAside(path);
            }
        }


        private static void TryMoveAside(string path)
        {
            try
            {
                var corruptPath = path + ".corrupt";

                if (File.Exists(corruptPath))
                {
                    File.Delete(corruptPath);
                }

                File.Move(path, corruptPath);
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
            {
                // Nothing more to do: the next save overwrites the file.
            }
        }


        [Serializable]
        private class Entry
        {
            public string key;
            public string value;
        }


        [Serializable]
        private class FileData
        {
            public int version;
            public List<Entry> entries = new();
        }
    }
}
