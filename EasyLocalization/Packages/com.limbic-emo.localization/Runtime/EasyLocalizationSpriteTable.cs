using System;
using System.Collections.Generic;
using UnityEngine;

namespace LimbicEmo.Localization
{
    [Serializable]
    public class LocalizedSpriteVariant
    {
        [Tooltip("Language code matching EasyLocalizationConfig (e.g. en, ja, zh-CN).")]
        public string languageCode = "en";

        public Sprite sprite;
    }

    [Serializable]
    public class LocalizedSpriteEntry
    {
        [Tooltip("Unique key/ID for this localized image (e.g. logo.title, btn.start).")]
        public string key = string.Empty;

        [Tooltip("Fallback sprite used when the active language has no sprite assigned.")]
        public Sprite fallbackSprite;

        public List<LocalizedSpriteVariant> variants = new List<LocalizedSpriteVariant>();

        public Sprite GetExactSprite(string languageCode)
        {
            if (string.IsNullOrEmpty(languageCode) || variants == null)
            {
                return null;
            }

            for (int i = 0; i < variants.Count; i++)
            {
                LocalizedSpriteVariant variant = variants[i];
                if (variant != null &&
                    string.Equals(variant.languageCode, languageCode, StringComparison.OrdinalIgnoreCase))
                {
                    return variant.sprite;
                }
            }

            return null;
        }

        public Sprite GetSprite(string languageCode)
        {
            Sprite exact = GetExactSprite(languageCode);
            return exact != null ? exact : fallbackSprite;
        }

        public void SetSprite(string languageCode, Sprite sprite)
        {
            if (string.IsNullOrEmpty(languageCode))
            {
                return;
            }

            if (variants == null)
            {
                variants = new List<LocalizedSpriteVariant>();
            }

            for (int i = 0; i < variants.Count; i++)
            {
                if (variants[i] != null &&
                    string.Equals(variants[i].languageCode, languageCode, StringComparison.OrdinalIgnoreCase))
                {
                    variants[i].sprite = sprite;
                    return;
                }
            }

            variants.Add(new LocalizedSpriteVariant
            {
                languageCode = languageCode,
                sprite = sprite
            });
        }
    }

    [CreateAssetMenu(
        fileName = "EasyLocalizationSpriteTable",
        menuName = "Limbic-Emo/EasyLocalization/Sprite Table",
        order = 1)]
    public class EasyLocalizationSpriteTable : ScriptableObject
    {
        public List<LocalizedSpriteEntry> entries = new List<LocalizedSpriteEntry>();

        public LocalizedSpriteEntry FindEntry(string key)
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

        public LocalizedSpriteEntry GetOrCreateEntry(string key)
        {
            LocalizedSpriteEntry existing = FindEntry(key);
            if (existing != null)
            {
                return existing;
            }

            if (entries == null)
            {
                entries = new List<LocalizedSpriteEntry>();
            }

            LocalizedSpriteEntry created = new LocalizedSpriteEntry { key = key };
            entries.Add(created);
            return created;
        }
    }
}

