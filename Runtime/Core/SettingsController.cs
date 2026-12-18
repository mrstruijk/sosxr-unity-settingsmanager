using UnityEngine;


namespace SOSXR.SettingsManager
{
    /// <summary>
    ///     Applies all settings at start and saves changes to disk. Put one in the first scene.
    /// </summary>
    /// <remarks>
    ///     Saves a short delay after the last change (so dragging a slider writes once), and whenever the app is paused or
    ///     loses focus. On Meta Quest, taking off the headset or opening the system menu pauses the app, and the OS can end
    ///     a paused app without calling OnApplicationQuit, so the pause save is the one that counts.
    /// </remarks>
    [DefaultExecutionOrder(-1000)]
    [DisallowMultipleComponent]
    public class SettingsController : MonoBehaviour
    {
        [SerializeField] private SettingsCollection m_settings;
        [Tooltip("Keep this object across scene loads. A second controller marked like this destroys itself.")]
        [SerializeField] private bool m_dontDestroyOnLoad = true;
        [Tooltip("Seconds after the last change before saving. 0 saves on the next frame.")]
        [SerializeField] [Min(0f)] private float m_saveDelay = 1f;
        [Tooltip("Log to the Console when settings are loaded and saved, with the file path.")]
        [SerializeField] private bool m_logSaves;

        private static SettingsController _persistentInstance;

        public SettingsCollection Settings => m_settings;


        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            _persistentInstance = null;
        }


        private void Awake()
        {
            if (!m_dontDestroyOnLoad)
            {
                return;
            }

            if (_persistentInstance != null && _persistentInstance != this)
            {
                Destroy(gameObject);

                return;
            }

            _persistentInstance = this;
            transform.SetParent(null);
            DontDestroyOnLoad(gameObject);
        }


        private void Start()
        {
            if (m_logSaves)
            {
                var store = SettingsStore.Default;
                Debug.Log($"[SettingsManager] Loaded {store.Count} stored values from '{store.FilePath}'.", this);
            }

            // Not in Awake: AudioMixer.SetFloat is ignored there.
            if (m_settings != null)
            {
                m_settings.ApplyAll();
            }
            else
            {
                Debug.LogWarning("[SettingsManager] SettingsController has no SettingsCollection, so settings are only applied when something reads them.", this);
            }
        }


        private void Update()
        {
            var store = SettingsStore.Default;

            if (store.IsDirty && Time.realtimeSinceStartup - store.DirtySince >= m_saveDelay)
            {
                Save();
            }
        }


        private void OnApplicationPause(bool paused)
        {
            if (paused)
            {
                Save();
            }
        }


        private void OnApplicationFocus(bool hasFocus)
        {
            if (!hasFocus)
            {
                Save();
            }
        }


        private void OnApplicationQuit()
        {
            Save();
        }


        private void OnDestroy()
        {
            if (_persistentInstance == this)
            {
                _persistentInstance = null;
                Save();
            }
        }


        /// <summary>Writes pending changes now.</summary>
        public void Save()
        {
            var store = SettingsStore.Default;
            var hadChanges = store.IsDirty;

            if (store.Save() && hadChanges && m_logSaves)
            {
                Debug.Log($"[SettingsManager] Saved {store.Count} values to '{store.FilePath}'.", this);
            }
        }


        /// <summary>Resets every setting in the collection. Hook this to a "Reset to defaults" button.</summary>
        public void ResetAllToDefault()
        {
            if (m_settings != null)
            {
                m_settings.ResetAllToDefault();
            }
        }
    }
}
