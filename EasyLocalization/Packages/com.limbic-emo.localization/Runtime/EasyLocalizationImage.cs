using System;
using System.Collections.Generic;
using UnityEngine;

namespace LimbicEmo.Localization
{
    /// <summary>
    /// Automatically swaps the Sprite/Texture on an Image, RawImage, or SpriteRenderer
    /// when the active language changes. Supports both centralized Sprite Table keys
    /// and per-component inline overrides.
    /// </summary>
    [AddComponentMenu("Limbic-Emo/EasyLocalization/EasyLocalization Image")]
    public class EasyLocalizationImage : MonoBehaviour
    {
        public enum SourceMode
        {
            TableKey,
            Inline
        }

        [SerializeField] private LocalizedImageTarget imageTarget = new LocalizedImageTarget();
        [SerializeField] private SourceMode sourceMode = SourceMode.TableKey;

        [Tooltip("Key/ID in an EasyLocalizationSpriteTable assigned on EasyLocalizationConfig.")]
        [SerializeField] private string key = string.Empty;

        [Header("Inline Mode (Optional)")]
        [SerializeField] private Sprite inlineFallbackSprite;
        [SerializeField] private List<LocalizedSpriteVariant> inlineVariants = new List<LocalizedSpriteVariant>();

        [Header("Display Options")]
        [Tooltip("Calls SetNativeSize() on Image / RawImage after swapping sprites.")]
        [SerializeField] private bool setNativeSize = false;

        public SourceMode Mode => sourceMode;
        public string Key => key;

        private void Reset()
        {
            imageTarget.Bind(this);
        }

        private void Awake()
        {
            imageTarget.Bind(this);
            if (!imageTarget.IsBound)
            {
                Debug.LogWarning(
                    $"[{nameof(EasyLocalizationImage)}] No UI.Image, UI.RawImage, or SpriteRenderer found on '{gameObject.name}'.",
                    this);
            }
        }

        private void OnEnable()
        {
            if (EasyLocalizationManager.Instance != null)
            {
                EasyLocalizationManager.Instance.OnLanguageChanged += Refresh;
            }
            Refresh();
        }

        private void OnDisable()
        {
            if (EasyLocalizationManager.Instance != null)
            {
                EasyLocalizationManager.Instance.OnLanguageChanged -= Refresh;
            }
        }

        /// <summary>
        /// Switches to TableKey mode with the specified key and refreshes immediately.
        /// </summary>
        public void SetKey(string newKey)
        {
            sourceMode = SourceMode.TableKey;
            key = newKey;
            Refresh();
        }

        /// <summary>
        /// Switches to Inline mode with the given variants and refreshes immediately.
        /// </summary>
        public void SetInlineVariants(List<LocalizedSpriteVariant> variants, Sprite fallback = null)
        {
            sourceMode = SourceMode.Inline;
            inlineVariants = variants ?? new List<LocalizedSpriteVariant>();
            inlineFallbackSprite = fallback;
            Refresh();
        }

        /// <summary>
        /// Updates the bound Image / RawImage / SpriteRenderer from the active language.
        /// </summary>
        public void Refresh()
        {
            EasyLocalizationManager manager = EasyLocalizationManager.Instance;
            if (manager == null)
            {
                return;
            }

            if (!imageTarget.IsBound)
            {
                imageTarget.Bind(this);
            }

            Sprite resolved = ResolveSprite(manager);
            if (resolved != null)
            {
                imageTarget.SetSprite(resolved, setNativeSize);
            }
        }

        private Sprite ResolveSprite(EasyLocalizationManager manager)
        {
            if (sourceMode == SourceMode.TableKey)
            {
                if (string.IsNullOrEmpty(key))
                {
                    return null;
                }

                return manager.GetSprite(key);
            }

            string langCode = manager.CurrentLanguageCode;
            if (!string.IsNullOrEmpty(langCode) && inlineVariants != null)
            {
                for (int i = 0; i < inlineVariants.Count; i++)
                {
                    LocalizedSpriteVariant variant = inlineVariants[i];
                    if (variant != null &&
                        string.Equals(variant.languageCode, langCode, StringComparison.OrdinalIgnoreCase) &&
                        variant.sprite != null)
                    {
                        return variant.sprite;
                    }
                }
            }

            return inlineFallbackSprite;
        }
    }
}

