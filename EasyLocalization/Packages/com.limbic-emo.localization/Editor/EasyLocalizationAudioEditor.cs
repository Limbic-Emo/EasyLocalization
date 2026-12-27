using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace LimbicEmo.Localization.Editor
{
    [CustomEditor(typeof(EasyLocalizationAudio))]
    [CanEditMultipleObjects]
    public class EasyLocalizationAudioEditor : UnityEditor.Editor
    {
        private SerializedProperty _audioSourceProp;
        private SerializedProperty _sourceModeProp;
        private SerializedProperty _keyProp;
        private SerializedProperty _inlineFallbackProp;
        private SerializedProperty _inlineVariantsProp;
        private SerializedProperty _continuePlayingProp;
        private SerializedProperty _keepPositionProp;

        private void OnEnable()
        {
            _audioSourceProp = serializedObject.FindProperty("audioSource");
            _sourceModeProp = serializedObject.FindProperty("sourceMode");
            _keyProp = serializedObject.FindProperty("key");
            _inlineFallbackProp = serializedObject.FindProperty("inlineFallbackClip");
            _inlineVariantsProp = serializedObject.FindProperty("inlineVariants");
            _continuePlayingProp = serializedObject.FindProperty("continuePlayingOnSwitch");
            _keepPositionProp = serializedObject.FindProperty("keepPlaybackPosition");
        }

        private void OnDisable()
        {
            EasyLocalizationAudioPreview.Stop();
        }

        public override void OnInspectorGUI()
        {
            serializedObject.Update();

            EditorGUILayout.PropertyField(_audioSourceProp);
            EditorGUILayout.Space(4);
            EditorGUILayout.PropertyField(_sourceModeProp);
            EditorGUILayout.Space(4);

            EasyLocalizationConfig config = EasyLocalizationUITextEditor.FindActiveConfig();
            EasyLocalizationAudio.SourceMode mode = (EasyLocalizationAudio.SourceMode)_sourceModeProp.enumValueIndex;

            if (mode == EasyLocalizationAudio.SourceMode.TableKey)
            {
                DrawTableKeySection(config);
            }
            else
            {
                DrawInlineSection(config);
            }

            EditorGUILayout.Space(6);
            EditorGUILayout.LabelField("Playback Options", EditorStyles.boldLabel);
            EditorGUILayout.PropertyField(_continuePlayingProp);
            using (new EditorGUI.DisabledScope(!_continuePlayingProp.boolValue && !_continuePlayingProp.hasMultipleDifferentValues))
            {
                EditorGUILayout.PropertyField(_keepPositionProp);
            }

            serializedObject.ApplyModifiedProperties();
        }

        private void DrawTableKeySection(EasyLocalizationConfig config)
        {
            EditorGUILayout.PropertyField(_keyProp, new GUIContent("Key"));

            List<string> keys = CollectAudioKeys(config, out Dictionary<string, LocalizedAudioEntry> entryMap);
            if (keys.Count > 0 && !_keyProp.hasMultipleDifferentValues)
            {
                int currentIdx = keys.IndexOf(_keyProp.stringValue);
                int popupIdx = currentIdx >= 0 ? currentIdx + 1 : 0;

                string[] options = new string[keys.Count + 1];
                options[0] = "(Select Audio Key...)";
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
            else if (config != null && keys.Count == 0)
            {
                EditorGUILayout.HelpBox(
                    "No audio keys found. Add an EasyLocalizationAudioTable to your EasyLocalizationConfig.",
                    MessageType.Info);
            }

            EditorGUILayout.Space(4);
            if (GUILayout.Button("Open Audio Table Editor"))
            {
                EasyLocalizationAudioTableWindow.OpenWindow();
            }

            // Per-language clip preview for current key
            if (!_keyProp.hasMultipleDifferentValues &&
                !string.IsNullOrEmpty(_keyProp.stringValue) &&
                entryMap.TryGetValue(_keyProp.stringValue, out LocalizedAudioEntry entry) &&
                entry != null &&
                config != null && config.languages != null && config.languages.Count > 0)
            {
                EditorGUILayout.Space(6);
                EditorGUILayout.BeginVertical(EditorStyles.helpBox);
                EditorGUILayout.LabelField("Audio Preview", EditorStyles.boldLabel);

                for (int i = 0; i < config.languages.Count; i++)
                {
                    string code = config.languages[i].code;
                    AudioClip exact = entry.GetExactClip(code);
                    AudioClip shown = exact != null ? exact : entry.fallbackClip;

                    EditorGUILayout.BeginHorizontal();
                    EditorGUILayout.LabelField(
                        exact != null ? code : $"{code}*",
                        GUILayout.Width(64f));

                    using (new EditorGUI.DisabledScope(true))
                    {
                        EditorGUILayout.ObjectField(shown, typeof(AudioClip), false);
                    }

                    DrawPlayButton(shown);
                    EditorGUILayout.EndHorizontal();
                }

                EditorGUILayout.LabelField("* = using fallback clip", EditorStyles.centeredGreyMiniLabel);
                EditorGUILayout.EndVertical();
            }
        }

        private void DrawInlineSection(EasyLocalizationConfig config)
        {
            EditorGUILayout.PropertyField(_inlineFallbackProp, new GUIContent("Fallback Clip"));
            EditorGUILayout.PropertyField(_inlineVariantsProp, new GUIContent("Language Clips"), true);

            if (config != null && config.languages != null && config.languages.Count > 0 && !_inlineVariantsProp.hasMultipleDifferentValues)
            {
                EditorGUILayout.Space(4);
                if (GUILayout.Button("Sync Languages from EasyLocalizationConfig"))
                {
                    SyncInlineLanguages(config);
                }
            }
        }

        private static void DrawPlayButton(AudioClip clip)
        {
            if (!EasyLocalizationAudioPreview.IsAvailable)
            {
                return;
            }

            bool isPlaying = clip != null && EasyLocalizationAudioPreview.CurrentClip == clip;
            using (new EditorGUI.DisabledScope(clip == null))
            {
                if (GUILayout.Button(isPlaying ? "Stop" : "Play", EditorStyles.miniButton, GUILayout.Width(46f)))
                {
                    if (isPlaying)
                    {
                        EasyLocalizationAudioPreview.Stop();
                    }
                    else
                    {
                        EasyLocalizationAudioPreview.Play(clip);
                    }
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
                elem.FindPropertyRelative("clip").objectReferenceValue = null;
                existing.Add(code);
            }
        }

        private static List<string> CollectAudioKeys(
            EasyLocalizationConfig config,
            out Dictionary<string, LocalizedAudioEntry> entryMap)
        {
            var keys = new List<string>();
            entryMap = new Dictionary<string, LocalizedAudioEntry>(StringComparer.Ordinal);

            if (config == null || config.audioTables == null)
            {
                return keys;
            }

            for (int t = 0; t < config.audioTables.Count; t++)
            {
                EasyLocalizationAudioTable table = config.audioTables[t];
                if (table == null || table.entries == null) continue;

                for (int i = 0; i < table.entries.Count; i++)
                {
                    LocalizedAudioEntry entry = table.entries[i];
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

