using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace LimbicEmo.Localization.Editor
{
    [CustomEditor(typeof(EasyLocalizationUIText))]
    [CanEditMultipleObjects]
    public class EasyLocalizationUITextEditor : UnityEditor.Editor
    {
        private SerializedProperty _textTargetProp;
        private SerializedProperty _keyProp;
        private SerializedProperty _useFormatArgsProp;
        private SerializedProperty _defaultArgsProp;

        private string[] _cachedKeys;
        private Dictionary<string, Dictionary<string, string>> _cachedPreview;
        private List<string> _cachedLangs;
        private double _lastRefreshTime;
        private readonly Dictionary<string, string> _quickRegisterValues =
            new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        private string _quickRegisterLastKey = string.Empty;

        private void OnEnable()
        {
            _textTargetProp = serializedObject.FindProperty("textTarget");
            _keyProp = serializedObject.FindProperty("key");
            _useFormatArgsProp = serializedObject.FindProperty("useFormatArgs");
            _defaultArgsProp = serializedObject.FindProperty("defaultArgs");
            RefreshPreviewCache();
        }

        public override void OnInspectorGUI()
        {
            serializedObject.Update();

            EditorGUILayout.PropertyField(_textTargetProp, true);
            EditorGUILayout.Space(4);

            // Key field + dropdown selector
            EditorGUILayout.PropertyField(_keyProp, new GUIContent("Key"));

            if (EditorApplication.timeSinceStartup - _lastRefreshTime > 2.0)
            {
                RefreshPreviewCache();
            }

            if (_cachedKeys != null && _cachedKeys.Length > 0 && !_keyProp.hasMultipleDifferentValues)
            {
                int currentIdx = Array.IndexOf(_cachedKeys, _keyProp.stringValue);
                int popupIdx = currentIdx >= 0 ? currentIdx + 1 : 0;

                string[] options = new string[_cachedKeys.Length + 1];
                options[0] = "(Select Key from CSV...)";
                Array.Copy(_cachedKeys, 0, options, 1, _cachedKeys.Length);

                EditorGUI.BeginChangeCheck();
                int nextIdx = EditorGUILayout.Popup("Pick Key", popupIdx, options);
                if (EditorGUI.EndChangeCheck() && nextIdx > 0)
                {
                    _keyProp.stringValue = _cachedKeys[nextIdx - 1];
                }
            }

            EditorGUILayout.Space(4);
            EditorGUILayout.PropertyField(_useFormatArgsProp);
            if (_useFormatArgsProp.boolValue)
            {
                EditorGUILayout.PropertyField(_defaultArgsProp, true);
            }

            serializedObject.ApplyModifiedProperties();

            EditorGUILayout.Space(4);
            if (GUILayout.Button("Open Text Table Editor"))
            {
                EasyLocalizationTextTableWindow.OpenWindow(_keyProp.hasMultipleDifferentValues ? null : _keyProp.stringValue);
            }

            // Live translation preview OR quick-register box for new keys
            if (!_keyProp.hasMultipleDifferentValues && !string.IsNullOrEmpty(_keyProp.stringValue))
            {
                string currentKey = _keyProp.stringValue.Trim();
                if (_cachedPreview != null && _cachedPreview.TryGetValue(currentKey, out var translations))
                {
                    EditorGUILayout.Space(6);
                    EditorGUILayout.BeginVertical(EditorStyles.helpBox);
                    EditorGUILayout.LabelField("Translation Preview", EditorStyles.boldLabel);
                    for (int i = 0; i < _cachedLangs.Count; i++)
                    {
                        string lang = _cachedLangs[i];
                        translations.TryGetValue(lang, out string text);
                        EditorGUILayout.LabelField(lang, text ?? string.Empty, EditorStyles.wordWrappedLabel);
                    }
                    EditorGUILayout.EndVertical();
                }
                else
                {
                    DrawQuickRegisterBox(currentKey);
                }
            }
        }

        private void DrawQuickRegisterBox(string newKey)
        {
            EasyLocalizationConfig config = FindActiveConfig();
            TextAsset targetCsv = GetPrimaryCsv(config);
            if (targetCsv == null)
            {
                return;
            }

            if (!string.Equals(_quickRegisterLastKey, newKey, StringComparison.Ordinal))
            {
                _quickRegisterLastKey = newKey;
                _quickRegisterValues.Clear();
            }

            List<string> langs = GetTargetLanguages(config);
            if (langs.Count == 0)
            {
                return;
            }

            EditorGUILayout.Space(6);
            EditorGUILayout.BeginVertical(EditorStyles.helpBox);
            EditorGUILayout.LabelField($"Key '{newKey}' not found — Quick Register to CSV", EditorStyles.boldLabel);

            for (int i = 0; i < langs.Count; i++)
            {
                string lang = langs[i];
                _quickRegisterValues.TryGetValue(lang, out string currentVal);
                string nextVal = EditorGUILayout.TextField(lang, currentVal ?? string.Empty);
                _quickRegisterValues[lang] = nextVal;
            }

            EditorGUILayout.Space(2);
            if (GUILayout.Button($"Add '{newKey}' to {targetCsv.name}.csv"))
            {
                if (CsvAssetUtility.AppendOrUpdateKey(targetCsv, newKey, _quickRegisterValues, langs))
                {
                    _quickRegisterValues.Clear();
                    RefreshPreviewCache();
                }
            }
            EditorGUILayout.EndVertical();
        }

        private TextAsset GetPrimaryCsv(EasyLocalizationConfig config)
        {
            if (config == null || config.csvTables == null) return null;
            for (int i = 0; i < config.csvTables.Count; i++)
            {
                if (config.csvTables[i] != null) return config.csvTables[i];
            }
            return null;
        }

        private List<string> GetTargetLanguages(EasyLocalizationConfig config)
        {
            var langs = new List<string>();
            if (config != null && config.languages != null)
            {
                for (int i = 0; i < config.languages.Count; i++)
                {
                    string code = config.languages[i]?.code;
                    if (!string.IsNullOrEmpty(code)) langs.Add(code);
                }
            }
            if (langs.Count == 0 && _cachedLangs != null)
            {
                langs.AddRange(_cachedLangs);
            }
            return langs;
        }

        private void RefreshPreviewCache()
        {
            _lastRefreshTime = EditorApplication.timeSinceStartup;
            EasyLocalizationConfig config = FindActiveConfig();
            if (config == null || config.csvTables == null || config.csvTables.Count == 0)
            {
                _cachedKeys = null;
                _cachedPreview = null;
                _cachedLangs = null;
                return;
            }

            var keys = new List<string>();
            var keySet = new HashSet<string>(StringComparer.Ordinal);
            var langs = new List<string>();
            var langSet = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var preview = new Dictionary<string, Dictionary<string, string>>(StringComparer.Ordinal);

            for (int t = 0; t < config.csvTables.Count; t++)
            {
                TextAsset csv = config.csvTables[t];
                if (csv == null) continue;

                List<string[]> rows = CsvParser.Parse(csv.text);
                if (rows.Count < 2) continue;

                string[] headers = rows[0];
                for (int col = 1; col < headers.Length; col++)
                {
                    string lang = headers[col].Trim();
                    if (!string.IsNullOrEmpty(lang) && langSet.Add(lang))
                    {
                        langs.Add(lang);
                    }
                }

                for (int r = 1; r < rows.Count; r++)
                {
                    string[] row = rows[r];
                    if (row.Length == 0) continue;

                    string key = row[0].Trim();
                    if (string.IsNullOrEmpty(key)) continue;

                    if (keySet.Add(key))
                    {
                        keys.Add(key);
                    }

                    if (!preview.TryGetValue(key, out var map))
                    {
                        map = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                        preview[key] = map;
                    }

                    for (int col = 1; col < headers.Length; col++)
                    {
                        string lang = headers[col].Trim();
                        if (string.IsNullOrEmpty(lang)) continue;
                        map[lang] = col < row.Length ? row[col] : string.Empty;
                    }
                }
            }

            _cachedKeys = keys.ToArray();
            _cachedPreview = preview;
            _cachedLangs = langs;
        }

        internal static EasyLocalizationConfig FindActiveConfig()
        {
#if UNITY_2023_1_OR_NEWER
            EasyLocalizationManager manager = UnityEngine.Object.FindFirstObjectByType<EasyLocalizationManager>();
#else
            EasyLocalizationManager manager = UnityEngine.Object.FindObjectOfType<EasyLocalizationManager>();
#endif
            if (manager != null && manager.Config != null)
            {
                return manager.Config;
            }

            string[] guids = AssetDatabase.FindAssets("t:EasyLocalizationConfig");
            if (guids.Length > 0)
            {
                string path = AssetDatabase.GUIDToAssetPath(guids[0]);
                return AssetDatabase.LoadAssetAtPath<EasyLocalizationConfig>(path);
            }

            return null;
        }
    }
}

