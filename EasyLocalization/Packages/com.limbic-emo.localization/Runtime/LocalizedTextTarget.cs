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

