using System;
using System.Collections.Generic;
using UnityEngine;

namespace LimbicEmo.Localization
{
    /// <summary>
    /// Automatically swaps the AudioClip on an AudioSource when the active language changes.
    /// Supports both centralized Audio Table keys and per-component inline overrides.
    /// If the source was playing during the switch, playback resumes with the new clip
    /// (optionally from the same time position).
    /// </summary>
    [AddComponentMenu("Limbic-Emo/EasyLocalization/EasyLocalization Audio")]
    [RequireComponent(typeof(AudioSource))]
    public class EasyLocalizationAudio : MonoBehaviour
    {
        public enum SourceMode
        {
            TableKey,
            Inline
        }

        [SerializeField] private AudioSource audioSource;
        [SerializeField] private SourceMode sourceMode = SourceMode.TableKey;

        [Tooltip("Key/ID in an EasyLocalizationAudioTable assigned on EasyLocalizationConfig.")]
        [SerializeField] private string key = string.Empty;

        [Header("Inline Mode (Optional)")]
        [SerializeField] private AudioClip inlineFallbackClip;
        [SerializeField] private List<LocalizedAudioVariant> inlineVariants = new List<LocalizedAudioVariant>();

        [Header("Playback Options")]
        [Tooltip("If the AudioSource is playing when the language changes, keep playing the new clip.")]
        [SerializeField] private bool continuePlayingOnSwitch = true;

        [Tooltip("When continuing playback, start the new clip at the same time position (useful for BGM; " +
                 "disable for voice lines so they restart from the beginning).")]
        [SerializeField] private bool keepPlaybackPosition = false;

        public SourceMode Mode => sourceMode;
        public string Key => key;
        public AudioSource Source => audioSource;

        private void Reset()
        {
            audioSource = GetComponent<AudioSource>();
        }

        private void Awake()
        {
            if (audioSource == null)
            {
                audioSource = GetComponent<AudioSource>();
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
        public void SetInlineVariants(List<LocalizedAudioVariant> variants, AudioClip fallback = null)
        {
            sourceMode = SourceMode.Inline;
            inlineVariants = variants ?? new List<LocalizedAudioVariant>();
            inlineFallbackClip = fallback;
            Refresh();
        }

        /// <summary>
        /// Returns the clip for the active language without touching the AudioSource.
        /// </summary>
        public AudioClip ResolveClip()
        {
            EasyLocalizationManager manager = EasyLocalizationManager.Instance;
            return manager == null ? null : ResolveClip(manager);
        }

        /// <summary>
        /// Updates the AudioSource clip from the active language.
        /// </summary>
        public void Refresh()
        {
            EasyLocalizationManager manager = EasyLocalizationManager.Instance;
            if (manager == null)
            {
                return;
            }

            if (audioSource == null)
            {
                audioSource = GetComponent<AudioSource>();
                if (audioSource == null)
                {
                    return;
                }
            }

            AudioClip resolved = ResolveClip(manager);
            if (resolved == null || resolved == audioSource.clip)
            {
                return;
            }

            bool wasPlaying = audioSource.isPlaying;
            float previousTime = audioSource.time;

            audioSource.clip = resolved;

            if (wasPlaying && continuePlayingOnSwitch)
            {
                if (keepPlaybackPosition)
                {
                    audioSource.time = Mathf.Min(previousTime, Mathf.Max(0f, resolved.length - 0.01f));
                }
                audioSource.Play();
            }
        }

        /// <summary>
        /// Refreshes the clip for the active language and plays it from the start.
        /// </summary>
        public void Play()
        {
            Refresh();
            if (audioSource != null && audioSource.clip != null)
            {
                audioSource.time = 0f;
                audioSource.Play();
            }
        }

        /// <summary>
        /// Plays the localized clip once via AudioSource.PlayOneShot without replacing the source's clip.
        /// </summary>
        public void PlayOneShot(float volumeScale = 1f)
        {
            if (audioSource == null)
            {
                audioSource = GetComponent<AudioSource>();
            }

            AudioClip clip = ResolveClip();
            if (audioSource != null && clip != null)
            {
                audioSource.PlayOneShot(clip, volumeScale);
            }
        }

        public void Stop()
        {
            if (audioSource != null)
            {
                audioSource.Stop();
            }
        }

        private AudioClip ResolveClip(EasyLocalizationManager manager)
        {
            if (sourceMode == SourceMode.TableKey)
            {
                return string.IsNullOrEmpty(key) ? null : manager.GetAudioClip(key);
            }

            string langCode = manager.CurrentLanguageCode;
            if (!string.IsNullOrEmpty(langCode) && inlineVariants != null)
            {
                for (int i = 0; i < inlineVariants.Count; i++)
                {
                    LocalizedAudioVariant variant = inlineVariants[i];
                    if (variant != null &&
                        string.Equals(variant.languageCode, langCode, StringComparison.OrdinalIgnoreCase) &&
                        variant.clip != null)
                    {
                        return variant.clip;
                    }
                }
            }

            return inlineFallbackClip;
        }
    }
}

