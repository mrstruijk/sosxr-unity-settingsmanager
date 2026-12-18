using System;
using System.Collections.Generic;
using UnityEngine;


namespace SOSXR.SettingsManager
{
    /// <summary>
    ///     Picks one of the project's Quality levels (Project Settings &gt; Quality) and applies it. Options come from the
    ///     Quality levels, so only the levels enabled for the current platform matter: on Quest, enable the Android levels
    ///     you want to offer.
    /// </summary>
    [CreateAssetMenu(fileName = "QualityLevelSetting", menuName = PackageConstants.CreateMenuRoot + "Quality Level Setting", order = 40)]
    public class QualityLevelSetting : ChoiceSetting
    {
        [Tooltip("Use the platform's default Quality level as the default, instead of the default index below.")]
        [SerializeField] private bool m_usePlatformDefault = true;
        [Tooltip("Also apply expensive changes such as anti-aliasing. Can hitch for a frame.")]
        [SerializeField] private bool m_applyExpensiveChanges = true;

        [NonSerialized] private int _platformDefault = -1;

        public override IReadOnlyList<string> Options => QualitySettings.names;

        public override int DefaultValue
        {
            get
            {
                if (!m_usePlatformDefault)
                {
                    return base.DefaultValue;
                }

                // Read once, before this setting changes the level.
                if (_platformDefault < 0)
                {
                    _platformDefault = QualitySettings.GetQualityLevel();
                }

                return _platformDefault;
            }
        }


        protected override void Apply()
        {
            if (QualitySettings.GetQualityLevel() != Value)
            {
                QualitySettings.SetQualityLevel(Value, m_applyExpensiveChanges);
            }
        }
    }
}
