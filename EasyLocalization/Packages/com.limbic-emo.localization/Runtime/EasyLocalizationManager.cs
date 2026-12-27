using System;
using System.Collections.Generic;
using UnityEngine;
#if LIMBICEMO_LOCALIZATION_TMP
using TMPro;
#endif

namespace LimbicEmo.Localization
{
    [DefaultExecutionOrder(-100)]
    [AddComponentMenu("Limbic-Emo/EasyLocalization/EasyLocalization Manager")]
    public class EasyLocalizationManager : MonoBehaviour
    {
        public static EasyLocalizationManager Instance { get; private set; }

        [SerializeField] private EasyLocalizationConfig config;
        [SerializeField] private bool dontDestroyOnLoad = false;

        private readonly Dictionary<string, Dictionary<string, string>> _tablesByLanguage =
            new Dictionary<string, Dictionary<string, string>>(StringComparer.OrdinalIgnoreCase);
        private readonly List<string> _allKeys = new List<string>();
        private readonly HashSet<string> _keySet = new HashSet<string>(StringComparer.Ordinal);
        private readonly List<string> _languageCodes = new List<string>();
        private readonly Dictionary<string, LocalizedSpriteEntry> _spriteEntries =
            new Dictionary<string, LocalizedSpriteEntry>(StringComparer.Ordinal);
        private readonly List<string> _allSpriteKeys = new List<string>();
        private readonly Dictionary<string, LocalizedAudioEntry> _audioEntries =
            new Dictionary<string, LocalizedAudioEntry>(StringComparer.Ordinal);
        private readonly List<string> _allAudioKeys = new List<string>();

        private bool _initialized;

        public EasyLocalizationConfig Config => config;
        public int CurrentLanguageIndex { get; private set; }
        public string CurrentLanguageCode { get; private set; } = string.Empty;
        public string CurrentLanguageDisplayName { get; private set; } = string.Empty;
        public int LanguageCount => config != null && config.languages != null && config.languages.Count > 0
            ? config.languages.Count
            : _languageCodes.Count;

#if LIMBICEMO_LOCALIZATION_TMP
        public TMP_FontAsset CurrentTmpFont { get; private set; }
#endif
        public Font CurrentLegacyFont { get; private set; }

        public IReadOnlyList<string> AllKeys => _allKeys;
        public IReadOnlyList<string> AllSpriteKeys => _allSpriteKeys;
        public IReadOnlyList<string> AllAudioKeys => _allAudioKeys;
        public IReadOnlyList<string> LanguageCodes => _languageCodes;

        public event Action OnLanguageChanged;

        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
                if (dontDestroyOnLoad)
                {
                    DontDestroyOnLoad(gameObject);
                }
            }
            else if (Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            if (config != null)
            {
                Initialize(config);
            }
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        /// <summary>
        /// Loads all CSV and Sprite tables from the given config (or the Inspector-assigned config) and selects the startup language.
        /// </summary>
        public void Initialize(EasyLocalizationConfig runtimeConfig = null)
        {
            if (runtimeConfig != null)
            {
                config = runtimeConfig;
            }

            if (config == null)
            {
                Debug.LogWarning($"[{nameof(EasyLocalizationManager)}] No EasyLocalizationConfig assigned.", this);
                return;
            }

            LoadTables();
            LoadSpriteTables();
            LoadAudioTables();
            _initialized = true;

            int startupIndex = ResolveStartupLanguageIndex();
            SetLanguage(startupIndex, savePreference: false);
        }

        /// <summary>
        /// Changes the active language by index (can be bound directly to Dropdown.onValueChanged).
        /// </summary>
        public void SetLanguage(int index)
        {
            SetLanguage(index, savePreference: true);
        }

        /// <summary>
        /// Changes the active language by language code (e.g. "en", "ja", "zh-CN").
        /// </summary>
        public bool SetLanguage(string languageCode)
        {
            if (config != null)
            {
                int idx = config.GetLanguageIndexByCode(languageCode);
                if (idx >= 0)
                {
                    SetLanguage(idx, savePreference: true);
                    return true;
                }
            }

            for (int i = 0; i < _languageCodes.Count; i++)
            {
                if (string.Equals(_languageCodes[i], languageCode, StringComparison.OrdinalIgnoreCase))
                {
                    SetLanguage(i, savePreference: true);
                    return true;
                }
            }

            Debug.LogWarning($"[{nameof(EasyLocalizationManager)}] Language code '{languageCode}' not found.", this);
            return false;
        }

        /// <summary>
        /// Cycles to the next configured language.
        /// </summary>
        public void NextLanguage()
        {
            int count = LanguageCount;
            if (count <= 0)
            {
                return;
            }

            SetLanguage((CurrentLanguageIndex + 1) % count);
        }

        public string GetText(string key)
        {
            if (TryGetText(key, out string value))
            {
                return value;
            }

            return string.IsNullOrEmpty(key) ? string.Empty : $"[Missing: {key}]";
        }

        public string GetText(string key, params object[] args)
        {
            string template = GetText(key);
            if (args == null || args.Length == 0)
            {
                return template;
            }

            try
            {
                return string.Format(template, args);
            }
            catch (FormatException)
            {
                Debug.LogWarning($"[{nameof(EasyLocalizationManager)}] Format error for key '{key}' with template '{template}'.", this);
                return template;
            }
        }

        public bool TryGetText(string key, out string value)
        {
            value = null;
            if (string.IsNullOrEmpty(key))
            {
                return false;
            }

            if (!_initialized && config != null)
            {
                Initialize(config);
            }

            if (!string.IsNullOrEmpty(CurrentLanguageCode) &&
                _tablesByLanguage.TryGetValue(CurrentLanguageCode, out var langDict) &&
                langDict.TryGetValue(key, out value))
            {
                return true;
            }

            return false;
        }

        public Sprite GetSprite(string key)
        {
            TryGetSprite(key, out Sprite sprite);
            return sprite;
        }

        public bool TryGetSprite(string key, out Sprite sprite)
        {
            sprite = null;
            if (string.IsNullOrEmpty(key))
            {
                return false;
            }

            if (!_initialized && config != null)
            {
                Initialize(config);
            }

            if (!_spriteEntries.TryGetValue(key, out LocalizedSpriteEntry entry) || entry == null)
            {
                return false;
            }

            sprite = entry.GetSprite(CurrentLanguageCode);
            if (sprite == null && config != null && config.languages != null && config.languages.Count > 0)
            {
                int defIdx = Mathf.Clamp(config.defaultLanguageIndex, 0, config.languages.Count - 1);
                sprite = entry.GetExactSprite(config.languages[defIdx].code);
            }

            return sprite != null;
        }

        public AudioClip GetAudioClip(string key)
        {
            TryGetAudioClip(key, out AudioClip clip);
            return clip;
        }

        public bool TryGetAudioClip(string key, out AudioClip clip)
        {
            clip = null;
            if (string.IsNullOrEmpty(key))
            {
                return false;
            }

            if (!_initialized && config != null)
            {
                Initialize(config);
            }

            if (!_audioEntries.TryGetValue(key, out LocalizedAudioEntry entry) || entry == null)
            {
                return false;
            }

            clip = entry.GetClip(CurrentLanguageCode);
            if (clip == null && config != null && config.languages != null && config.languages.Count > 0)
            {
                int defIdx = Mathf.Clamp(config.defaultLanguageIndex, 0, config.languages.Count - 1);
                clip = entry.GetExactClip(config.languages[defIdx].code);
            }

            return clip != null;
        }

        private void SetLanguage(int index, bool savePreference)
        {
            int count = LanguageCount;
            if (count <= 0)
            {
                return;
            }

            int clampedIndex = Mathf.Clamp(index, 0, count - 1);
            CurrentLanguageIndex = clampedIndex;

            if (config != null && config.languages != null && clampedIndex < config.languages.Count)
            {
                LanguageEntry entry = config.languages[clampedIndex];
                CurrentLanguageCode = entry.code;
                CurrentLanguageDisplayName = string.IsNullOrEmpty(entry.displayName) ? entry.code : entry.displayName;
#if LIMBICEMO_LOCALIZATION_TMP
                CurrentTmpFont = entry.tmpFont;
#endif
                CurrentLegacyFont = entry.legacyFont;
            }
            else if (clampedIndex < _languageCodes.Count)
            {
                CurrentLanguageCode = _languageCodes[clampedIndex];
                CurrentLanguageDisplayName = CurrentLanguageCode;
            }

            if (savePreference && config != null && config.saveLanguagePreference && !string.IsNullOrEmpty(config.playerPrefsKey))
            {
                PlayerPrefs.SetString(config.playerPrefsKey, CurrentLanguageCode);
                PlayerPrefs.Save();
            }

            OnLanguageChanged?.Invoke();
        }

        private int ResolveStartupLanguageIndex()
        {
            if (config == null)
            {
                return 0;
            }

            if (config.saveLanguagePreference &&
                !string.IsNullOrEmpty(config.playerPrefsKey) &&
                PlayerPrefs.HasKey(config.playerPrefsKey))
            {
                string savedCode = PlayerPrefs.GetString(config.playerPrefsKey);
                int savedIdx = config.GetLanguageIndexByCode(savedCode);
                if (savedIdx >= 0)
                {
                    return savedIdx;
                }
            }

            if (config.autoDetectSystemLanguage)
            {
                int sysIdx = config.GetLanguageIndexBySystemLanguage(Application.systemLanguage);
                if (sysIdx >= 0)
                {
                    return sysIdx;
                }
            }

            return Mathf.Clamp(config.defaultLanguageIndex, 0, Mathf.Max(0, LanguageCount - 1));
        }

        private void LoadTables()
        {
            _tablesByLanguage.Clear();
            _allKeys.Clear();
            _keySet.Clear();
            _languageCodes.Clear();

            if (config == null || config.csvTables == null)
            {
                return;
            }

            for (int t = 0; t < config.csvTables.Count; t++)
            {
                TextAsset csv = config.csvTables[t];
                if (csv == null)
                {
                    continue;
                }

                List<string[]> rows = CsvParser.Parse(csv.text);
                if (rows.Count < 2)
                {
                    continue;
                }

                string[] headers = rows[0];
                for (int col = 1; col < headers.Length; col++)
                {
                    string langCode = headers[col].Trim();
                    if (string.IsNullOrEmpty(langCode))
                    {
                        continue;
                    }

                    if (!_tablesByLanguage.ContainsKey(langCode))
                    {
                        _tablesByLanguage[langCode] = new Dictionary<string, string>(StringComparer.Ordinal);
                        _languageCodes.Add(langCode);
                    }
                }

                for (int r = 1; r < rows.Count; r++)
                {
                    string[] row = rows[r];
                    if (row.Length == 0)
                    {
                        continue;
                    }

                    string key = row[0].Trim();
                    if (string.IsNullOrEmpty(key))
                    {
                        continue;
                    }

                    if (_keySet.Add(key))
                    {
                        _allKeys.Add(key);
                    }

                    for (int col = 1; col < headers.Length; col++)
                    {
                        string langCode = headers[col].Trim();
                        if (string.IsNullOrEmpty(langCode))
                        {
                            continue;
                        }

                        string cellValue = col < row.Length ? row[col] : string.Empty;
                        _tablesByLanguage[langCode][key] = cellValue;
                    }
                }
            }
        }

        private void LoadAudioTables()
        {
            _audioEntries.Clear();
            _allAudioKeys.Clear();

            if (config == null || config.audioTables == null)
            {
                return;
            }

            for (int t = 0; t < config.audioTables.Count; t++)
            {
                EasyLocalizationAudioTable table = config.audioTables[t];
                if (table == null || table.entries == null)
                {
                    continue;
                }

                for (int i = 0; i < table.entries.Count; i++)
                {
                    LocalizedAudioEntry entry = table.entries[i];
                    if (entry == null || string.IsNullOrEmpty(entry.key))
                    {
                        continue;
                    }

                    string trimmedKey = entry.key.Trim();
                    if (!_audioEntries.ContainsKey(trimmedKey))
                    {
                        _allAudioKeys.Add(trimmedKey);
                    }
                    _audioEntries[trimmedKey] = entry;
                }
            }
        }

        private void LoadSpriteTables()
        {
            _spriteEntries.Clear();
            _allSpriteKeys.Clear();

            if (config == null || config.spriteTables == null)
            {
                return;
            }

            for (int t = 0; t < config.spriteTables.Count; t++)
            {
                EasyLocalizationSpriteTable table = config.spriteTables[t];
                if (table == null || table.entries == null)
                {
                    continue;
                }

                for (int i = 0; i < table.entries.Count; i++)
                {
                    LocalizedSpriteEntry entry = table.entries[i];
                    if (entry == null || string.IsNullOrEmpty(entry.key))
                    {
                        continue;
                    }

                    string trimmedKey = entry.key.Trim();
                    if (!_spriteEntries.ContainsKey(trimmedKey))
                    {
                        _allSpriteKeys.Add(trimmedKey);
                    }
                    _spriteEntries[trimmedKey] = entry;
                }
            }
        }
    }
}

