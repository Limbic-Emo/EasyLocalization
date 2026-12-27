using System;
using System.Collections.Generic;
using UnityEngine;
#if LIMBICEMO_LOCALIZATION_TMP
using TMPro;
#endif

namespace LimbicEmo.Localization
{
    [Serializable]
    public class LanguageEntry
    {
        [Tooltip("Language code matching the CSV header column (e.g. en, ja, zh-CN).")]
        public string code = "en";

        [Tooltip("Human-readable name shown in UI (e.g. English, 日本語, 简体中文).")]
        public string displayName = "English";

        [Tooltip("Optional Unity SystemLanguage used when autoDetectSystemLanguage is enabled.")]
        public SystemLanguage systemLanguage = SystemLanguage.English;

#if LIMBICEMO_LOCALIZATION_TMP
        [Tooltip("TextMeshPro font asset for this language.")]
        public TMP_FontAsset tmpFont;
#endif

        [Tooltip("Legacy UnityEngine.UI.Text font for this language.")]
        public Font legacyFont;
    }

    [CreateAssetMenu(
        fileName = "EasyLocalizationConfig",
        menuName = "Limbic-Emo/EasyLocalization/Config",
        order = 0)]
    public class EasyLocalizationConfig : ScriptableObject
    {
        [Header("Data Tables")]
        [Tooltip("One or more CSV TextAssets. First column is key; remaining columns match language codes.")]
        public List<TextAsset> csvTables = new List<TextAsset>();

        [Tooltip("One or more EasyLocalizationSpriteTable assets for localized Images / RawImages / SpriteRenderers.")]
        public List<EasyLocalizationSpriteTable> spriteTables = new List<EasyLocalizationSpriteTable>();

        [Tooltip("One or more EasyLocalizationAudioTable assets for localized AudioClips (voice-overs, BGM, SFX).")]
        public List<EasyLocalizationAudioTable> audioTables = new List<EasyLocalizationAudioTable>();

        [Header("Languages")]
        public List<LanguageEntry> languages = new List<LanguageEntry>
        {
            new LanguageEntry
            {
                code = "en",
                displayName = "English",
                systemLanguage = SystemLanguage.English
            },
            new LanguageEntry
            {
                code = "ja",
                displayName = "日本語",
                systemLanguage = SystemLanguage.Japanese
            }
        };

        [Header("Startup & Persistence")]
        [Tooltip("Default language index used when no saved preference or system language match is found.")]
        public int defaultLanguageIndex = 0;

        [Tooltip("Automatically select the language matching Application.systemLanguage on first launch.")]
        public bool autoDetectSystemLanguage = false;

        [Tooltip("Save and restore the selected language using PlayerPrefs.")]
        public bool saveLanguagePreference = true;

        public string playerPrefsKey = "LimbicEmo.EasyLocalization.Language";

        public int GetLanguageIndexByCode(string code)
        {
            if (string.IsNullOrEmpty(code))
            {
                return -1;
            }

            for (int i = 0; i < languages.Count; i++)
            {
                if (languages[i] != null &&
                    string.Equals(languages[i].code, code, StringComparison.OrdinalIgnoreCase))
                {
                    return i;
                }
            }

            return -1;
        }

        public int GetLanguageIndexBySystemLanguage(SystemLanguage sysLang)
        {
            for (int i = 0; i < languages.Count; i++)
            {
                if (languages[i] != null && languages[i].systemLanguage == sysLang)
                {
                    return i;
                }
            }

            return -1;
        }
    }
}

