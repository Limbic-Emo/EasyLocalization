using System;
using UnityEngine;
using UnityEngine.UI;
#if LIMBICEMO_LOCALIZATION_TMP
using TMPro;
#endif

namespace LimbicEmo.Localization
{
    /// <summary>
    /// Wraps either a TMP_Text or a legacy UnityEngine.UI.Text component so localization
    /// components can update text and fonts uniformly.
    /// </summary>
    [Serializable]
    public class LocalizedTextTarget
    {
#if LIMBICEMO_LOCALIZATION_TMP
        [SerializeField] private TMP_Text tmpText;
#endif
        [SerializeField] private Text legacyText;

        [Header("Legacy Text Options")]
        [Tooltip("Automatically enables Best Fit on the legacy UnityEngine.UI.Text so fonts with taller line height " +
                 "(e.g. Japanese / CJK fonts) shrink to fit instead of being truncated. The text's current font size " +
                 "becomes the max size. Ignored if Best Fit is already enabled on the Text.")]
        [SerializeField] private bool autoBestFit = true;

        [Tooltip("Minimum font size used by Best Fit.")]
        [Min(1)]
        [SerializeField] private int bestFitMinSize = 10;

        private bool _bestFitApplied;

        public bool IsBound
        {
            get
            {
#if LIMBICEMO_LOCALIZATION_TMP
                if (tmpText != null) return true;
#endif
                return legacyText != null;
            }
        }

        public void Bind(Component owner)
        {
            if (owner == null)
            {
                return;
            }

#if LIMBICEMO_LOCALIZATION_TMP
            if (tmpText == null)
            {
                tmpText = owner.GetComponent<TMP_Text>();
            }
#endif
            if (legacyText == null)
            {
                legacyText = owner.GetComponent<Text>();
            }
        }

        public void ApplyFont(EasyLocalizationManager manager)
        {
            if (manager == null)
            {
                return;
            }

            EnsureBestFit();

#if LIMBICEMO_LOCALIZATION_TMP
            if (tmpText != null && manager.CurrentTmpFont != null && tmpText.font != manager.CurrentTmpFont)
            {
                tmpText.font = manager.CurrentTmpFont;
            }
#endif
            if (legacyText != null && manager.CurrentLegacyFont != null && legacyText.font != manager.CurrentLegacyFont)
            {
                legacyText.font = manager.CurrentLegacyFont;
            }
        }

        /// <summary>
        /// Enables Best Fit on the legacy Text once (max size = its current font size) so taller-line-height
        /// fonts such as Japanese do not get truncated by Vertical Overflow = Truncate.
        /// </summary>
        private void EnsureBestFit()
        {
            if (_bestFitApplied || !autoBestFit || legacyText == null)
            {
                return;
            }

            _bestFitApplied = true;

            if (legacyText.resizeTextForBestFit)
            {
                return;
            }

            int minSize = Mathf.Max(1, bestFitMinSize);
            legacyText.resizeTextMinSize = minSize;
            legacyText.resizeTextMaxSize = Mathf.Max(legacyText.fontSize, minSize);
            legacyText.resizeTextForBestFit = true;
        }

        public void SetText(string value)
        {
#if LIMBICEMO_LOCALIZATION_TMP
            if (tmpText != null)
            {
                tmpText.text = value;
            }
#endif
            if (legacyText != null)
            {
                legacyText.text = value;
            }
        }
    }
}

