using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace LimbicEmo.Localization.Editor
{
    [CustomEditor(typeof(EasyLocalizationImage))]
    [CanEditMultipleObjects]
    public class EasyLocalizationImageEditor : UnityEditor.Editor
    {
        private SerializedProperty _imageTargetProp;
        private SerializedProperty _sourceModeProp;
        private SerializedProperty _keyProp;
        private SerializedProperty _inlineFallbackProp;
        private SerializedProperty _inlineVariantsProp;
        private SerializedProperty _setNativeSizeProp;

        private void OnEnable()
        {
            _imageTargetProp = serializedObject.FindProperty("imageTarget");
            _sourceModeProp = serializedObject.FindProperty("sourceMode");
            _keyProp = serializedObject.FindProperty("key");
            _inlineFallbackProp = serializedObject.FindProperty("inlineFallbackSprite");
            _inlineVariantsProp = serializedObject.FindProperty("inlineVariants");
            _setNativeSizeProp = serializedObject.FindProperty("setNativeSize");
        }

        public override void OnInspectorGUI()
        {
            serializedObject.Update();

            EditorGUILayout.PropertyField(_imageTargetProp, true);
            EditorGUILayout.Space(4);
            EditorGUILayout.PropertyField(_sourceModeProp);
            EditorGUILayout.PropertyField(_setNativeSizeProp);
            EditorGUILayout.Space(4);

            EasyLocalizationConfig config = EasyLocalizationUITextEditor.FindActiveConfig();
            EasyLocalizationImage.SourceMode mode = (EasyLocalizationImage.SourceMode)_sourceModeProp.enumValueIndex;

            if (mode == EasyLocalizationImage.SourceMode.TableKey)
            {
                DrawTableKeySection(config);
            }
            else
            {
                DrawInlineSection(config);
            }

            serializedObject.ApplyModifiedProperties();
        }

        private void DrawTableKeySection(EasyLocalizationConfig config)
        {
            EditorGUILayout.PropertyField(_keyProp, new GUIContent("Key"));

            List<string> keys = CollectSpriteKeys(config, out Dictionary<string, LocalizedSpriteEntry> entryMap);
            if (keys.Count > 0 && !_keyProp.hasMultipleDifferentValues)
            {
                int currentIdx = keys.IndexOf(_keyProp.stringValue);
                int popupIdx = currentIdx >= 0 ? currentIdx + 1 : 0;

                string[] options = new string[keys.Count + 1];
                options[0] = "(Select Sprite Key...)";
                for (int i = 0; i < keys.Count; i++)
                {
                    options[i + 1] = keys[i];
                }

                EditorGUI.BeginChangeCheck();
                int nextIdx = EditorGUILayout.Popup("Pick Key", popupIdx, options);
                if (EditorGUI.EndChangeCheck() && nextIdx > 0)
                {
                    _keyProp.stringValue = keys[nextIdx - 1];
                }
            }

            EditorGUILayout.Space(4);
            if (GUILayout.Button("Open Sprite Table Editor"))
            {
                EasyLocalizationSpriteTableWindow.OpenWindow();
            }

            // Live thumbnail preview for current key
            if (!_keyProp.hasMultipleDifferentValues &&
                !string.IsNullOrEmpty(_keyProp.stringValue) &&
                entryMap.TryGetValue(_keyProp.stringValue, out LocalizedSpriteEntry entry) &&
                entry != null &&
                config != null && config.languages != null && config.languages.Count > 0)
            {
                EditorGUILayout.Space(6);
                EditorGUILayout.BeginVertical(EditorStyles.helpBox);
                EditorGUILayout.LabelField("Sprite Preview", EditorStyles.boldLabel);

                EditorGUILayout.BeginHorizontal();
                for (int i = 0; i < config.languages.Count; i++)
                {
                    string code = config.languages[i].code;
                    Sprite exact = entry.GetExactSprite(code);
                    Sprite shown = exact != null ? exact : entry.fallbackSprite;

                    EditorGUILayout.BeginVertical(GUILayout.Width(68));
                    EditorGUILayout.LabelField(
                        exact != null ? code : $"{code}*",
                        EditorStyles.centeredGreyMiniLabel,
                        GUILayout.Width(64));

                    using (new EditorGUI.DisabledScope(true))
                    {
                        EditorGUILayout.ObjectField(shown, typeof(Sprite), false, GUILayout.Width(60), GUILayout.Height(60));
                    }
                    EditorGUILayout.EndVertical();
                }
                EditorGUILayout.EndHorizontal();
                EditorGUILayout.EndVertical();
            }
        }

        private void DrawInlineSection(EasyLocalizationConfig config)
        {
            EditorGUILayout.PropertyField(_inlineFallbackProp, new GUIContent("Fallback Sprite"));
            EditorGUILayout.PropertyField(_inlineVariantsProp, new GUIContent("Language Sprites"), true);

            if (config != null && config.languages != null && config.languages.Count > 0 && !_inlineVariantsProp.hasMultipleDifferentValues)
            {
                EditorGUILayout.Space(4);
                if (GUILayout.Button("Sync Languages from EasyLocalizationConfig"))
                {
                    SyncInlineLanguages(config);
                }
            }
        }

        private void SyncInlineLanguages(EasyLocalizationConfig config)
        {
            var existing = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < _inlineVariantsProp.arraySize; i++)
            {
                SerializedProperty codeProp = _inlineVariantsProp.GetArrayElementAtIndex(i).FindPropertyRelative("languageCode");
                if (codeProp != null && !string.IsNullOrEmpty(codeProp.stringValue))
                {
                    existing.Add(codeProp.stringValue);
                }
            }

            for (int i = 0; i < config.languages.Count; i++)
            {
                string code = config.languages[i].code;
                if (string.IsNullOrEmpty(code) || existing.Contains(code))
                {
                    continue;
                }

                int newIndex = _inlineVariantsProp.arraySize;
                _inlineVariantsProp.InsertArrayElementAtIndex(newIndex);
                SerializedProperty elem = _inlineVariantsProp.GetArrayElementAtIndex(newIndex);
                elem.FindPropertyRelative("languageCode").stringValue = code;
                elem.FindPropertyRelative("sprite").objectReferenceValue = null;
                existing.Add(code);
            }
        }

        private static List<string> CollectSpriteKeys(
            EasyLocalizationConfig config,
            out Dictionary<string, LocalizedSpriteEntry> entryMap)
        {
            var keys = new List<string>();
            entryMap = new Dictionary<string, LocalizedSpriteEntry>(StringComparer.Ordinal);

            if (config == null || config.spriteTables == null)
            {
                return keys;
            }

            for (int t = 0; t < config.spriteTables.Count; t++)
            {
                EasyLocalizationSpriteTable table = config.spriteTables[t];
                if (table == null || table.entries == null) continue;

                for (int i = 0; i < table.entries.Count; i++)
                {
                    LocalizedSpriteEntry entry = table.entries[i];
                    if (entry == null || string.IsNullOrEmpty(entry.key)) continue;

                    string k = entry.key.Trim();
                    if (!entryMap.ContainsKey(k))
                    {
                        keys.Add(k);
                    }
                    entryMap[k] = entry;
                }
            }

            return keys;
        }
    }
}

