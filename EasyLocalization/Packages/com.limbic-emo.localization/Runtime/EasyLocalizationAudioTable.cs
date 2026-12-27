using System;
using System.Collections.Generic;
using UnityEngine;

namespace LimbicEmo.Localization
{
    [Serializable]
    public class LocalizedAudioVariant
    {
        [Tooltip("Language code matching EasyLocalizationConfig (e.g. en, ja, zh-CN).")]
        public string languageCode = "en";

        public AudioClip clip;
    }

    [Serializable]
    public class LocalizedAudioEntry
    {
        [Tooltip("Unique key/ID for this localized audio (e.g. voice.welcome, bgm.title).")]
        public string key = string.Empty;

        [Tooltip("Fallback clip used when the active language has no clip assigned.")]
        public AudioClip fallbackClip;

        public List<LocalizedAudioVariant> variants = new List<LocalizedAudioVariant>();

        public AudioClip GetExactClip(string languageCode)
        {
            if (string.IsNullOrEmpty(languageCode) || variants == null)
            {
                return null;
            }

            for (int i = 0; i < variants.Count; i++)
            {
                LocalizedAudioVariant variant = variants[i];
                if (variant != null &&
                    string.Equals(variant.languageCode, languageCode, StringComparison.OrdinalIgnoreCase))
                {
                    return variant.clip;
                }
            }

            return null;
        }

        public AudioClip GetClip(string languageCode)
        {
            AudioClip exact = GetExactClip(languageCode);
            return exact != null ? exact : fallbackClip;
        }

        public void SetClip(string languageCode, AudioClip clip)
        {
            if (string.IsNullOrEmpty(languageCode))
            {
                return;
            }

            if (variants == null)
            {
                variants = new List<LocalizedAudioVariant>();
            }

            for (int i = 0; i < variants.Count; i++)
            {
                if (variants[i] != null &&
                    string.Equals(variants[i].languageCode, languageCode, StringComparison.OrdinalIgnoreCase))
                {
                    variants[i].clip = clip;
                    return;
                }
            }

            variants.Add(new LocalizedAudioVariant
            {
                languageCode = languageCode,
                clip = clip
            });
        }
    }

    [CreateAssetMenu(
        fileName = "EasyLocalizationAudioTable",
        menuName = "Limbic-Emo/EasyLocalization/Audio Table",
        order = 2)]
    public class EasyLocalizationAudioTable : ScriptableObject
    {
        public List<LocalizedAudioEntry> entries = new List<LocalizedAudioEntry>();

        public LocalizedAudioEntry FindEntry(string key)
        {
            if (string.IsNullOrEmpty(key) || entries == null)
            {
                return null;
            }

            for (int i = 0; i < entries.Count; i++)
            {
                if (entries[i] != null &&
                    string.Equals(entries[i].key, key, StringComparison.Ordinal))
                {
                    return entries[i];
                }
            }

            return null;
        }

        public LocalizedAudioEntry GetOrCreateEntry(string key)
        {
            LocalizedAudioEntry existing = FindEntry(key);
            if (existing != null)
            {
                return existing;
            }

            if (entries == null)
            {
                entries = new List<LocalizedAudioEntry>();
            }

            LocalizedAudioEntry created = new LocalizedAudioEntry { key = key };
            entries.Add(created);
            return created;
        }
    }
}

