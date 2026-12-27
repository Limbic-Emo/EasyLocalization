using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEngine;

namespace LimbicEmo.Localization.Editor
{
    /// <summary>
    /// Small helper that plays AudioClips inside the Editor (outside Play Mode) by calling Unity's
    /// internal AudioUtil through reflection. If the internal API is unavailable in the current
    /// Unity version, <see cref="IsAvailable"/> returns false and the preview buttons are hidden.
    /// </summary>
    internal static class EasyLocalizationAudioPreview
    {
        private static readonly Type AudioUtilType =
            typeof(UnityEditor.Editor).Assembly.GetType("UnityEditor.AudioUtil");

        private static MethodInfo _play;
        private static MethodInfo _stopAll;
        private static bool _resolved;

        public static AudioClip CurrentClip { get; private set; }

        public static bool IsAvailable
        {
            get
            {
                Resolve();
                return _play != null && _stopAll != null;
            }
        }

        public static void Play(AudioClip clip)
        {
            Resolve();
            if (clip == null || _play == null)
            {
                return;
            }

            Stop();

            ParameterInfo[] ps = _play.GetParameters();
            object[] args;
            if (ps.Length == 3)
            {
                args = new object[] { clip, 0, false };      // PlayPreviewClip(clip, startSample, loop)
            }
            else if (ps.Length == 1)
            {
                args = new object[] { clip };                // PlayClip(clip)
            }
            else
            {
                return;
            }

            _play.Invoke(null, args);
            CurrentClip = clip;
        }

        public static void Stop()
        {
            Resolve();
            if (_stopAll != null)
            {
                _stopAll.Invoke(null, null);
            }
            CurrentClip = null;
        }

        private static void Resolve()
        {
            if (_resolved)
            {
                return;
            }
            _resolved = true;

            if (AudioUtilType == null)
            {
                return;
            }

            const BindingFlags flags = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;

            _play = AudioUtilType.GetMethod(
                "PlayPreviewClip", flags, null,
                new[] { typeof(AudioClip), typeof(int), typeof(bool) }, null);
            if (_play == null)
            {
                _play = AudioUtilType.GetMethod("PlayClip", flags, null, new[] { typeof(AudioClip) }, null);
            }

            _stopAll = AudioUtilType.GetMethod("StopAllPreviewClips", flags, null, Type.EmptyTypes, null);
            if (_stopAll == null)
            {
                _stopAll = AudioUtilType.GetMethod("StopAllClips", flags, null, Type.EmptyTypes, null);
            }
        }
    }

    /// <summary>
    /// Matrix-style Editor window for managing EasyLocalizationAudioTable entries across all languages,
    /// highlighting missing clips, previewing audio, and batch-importing clips by naming convention
    /// (e.g. welcome_en, welcome_ja).
    /// </summary>
    public class EasyLocalizationAudioTableWindow : EditorWindow
    {
        private EasyLocalizationConfig _config;
        private EasyLocalizationAudioTable _table;
        private string _searchFilter = string.Empty;
        private string _newKeyName = string.Empty;
        private bool _showMissingOnly = false;
        private Vector2 _scrollPos;

        [MenuItem("Tools/EasyLocalization/Audio Table Editor", false, 11)]
        public static void OpenWindow()
        {
            EasyLocalizationAudioTableWindow window = GetWindow<EasyLocalizationAudioTableWindow>("Audio Table Editor");
            window.minSize = new Vector2(680f, 420f);
            window.Show();
        }

        private void OnEnable()
        {
            AutoResolveAssets();
        }

        private void OnDisable()
        {
            EasyLocalizationAudioPreview.Stop();
        }

        private void AutoResolveAssets()
        {
            if (_config == null)
            {
                _config = EasyLocalizationUITextEditor.FindActiveConfig();
            }

            if (_table == null && _config != null && _config.audioTables != null)
            {
                for (int i = 0; i < _config.audioTables.Count; i++)
                {
                    if (_config.audioTables[i] != null)
                    {
                        _table = _config.audioTables[i];
                        break;
                    }
                }
            }

            if (_table == null)
            {
                string[] guids = AssetDatabase.FindAssets("t:EasyLocalizationAudioTable");
                if (guids.Length > 0)
                {
                    _table = AssetDatabase.LoadAssetAtPath<EasyLocalizationAudioTable>(AssetDatabase.GUIDToAssetPath(guids[0]));
                }
            }
        }

        private void OnGUI()
        {
            DrawHeaderBar();

            if (_table == null)
            {
                EditorGUILayout.Space(12);
                EditorGUILayout.HelpBox(
                    "Assign an existing EasyLocalizationAudioTable above or click 'New Audio Table' to create one.",
                    MessageType.Info);
                return;
            }

            List<string> languages = GetLanguageCodes();
            if (languages.Count == 0)
            {
                EditorGUILayout.HelpBox(
                    "No languages found. Assign an EasyLocalizationConfig with at least one LanguageEntry.",
                    MessageType.Warning);
                return;
            }

            DrawToolbar(languages);
            EditorGUILayout.Space(6);
            DrawMatrixTable(languages);
        }

        private void DrawHeaderBar()
        {
            EditorGUILayout.BeginVertical(EditorStyles.helpBox);

            EditorGUILayout.BeginHorizontal();
            _config = (EasyLocalizationConfig)EditorGUILayout.ObjectField("EasyLocalization Config", _config, typeof(EasyLocalizationConfig), false);
            if (_config != null && _table != null && (_config.audioTables == null || !_config.audioTables.Contains(_table)))
            {
                if (GUILayout.Button("Link Table to Config", GUILayout.Width(145f)))
                {
                    Undo.RecordObject(_config, "Link Audio Table");
                    if (_config.audioTables == null) _config.audioTables = new List<EasyLocalizationAudioTable>();
                    _config.audioTables.Add(_table);
                    EditorUtility.SetDirty(_config);
                    AssetDatabase.SaveAssets();
                }
            }
            EditorGUILayout.EndHorizontal();

            EditorGUILayout.BeginHorizontal();
            _table = (EasyLocalizationAudioTable)EditorGUILayout.ObjectField("Audio Table", _table, typeof(EasyLocalizationAudioTable), false);
            if (GUILayout.Button("New Audio Table", GUILayout.Width(130f)))
            {
                CreateNewAudioTable();
            }
            EditorGUILayout.EndHorizontal();

            EditorGUILayout.EndVertical();
        }

        private void DrawToolbar(List<string> languages)
        {
            EditorGUILayout.BeginHorizontal(EditorStyles.toolbar);

            GUILayout.Label("Search:", GUILayout.Width(50f));
            _searchFilter = EditorGUILayout.TextField(_searchFilter, EditorStyles.toolbarSearchField, GUILayout.MinWidth(140f));
            _showMissingOnly = GUILayout.Toggle(_showMissingOnly, "Missing Only", EditorStyles.toolbarButton, GUILayout.Width(95f));

            GUILayout.FlexibleSpace();

            if (EasyLocalizationAudioPreview.IsAvailable &&
                GUILayout.Button("Stop Preview", EditorStyles.toolbarButton, GUILayout.Width(90f)))
            {
                EasyLocalizationAudioPreview.Stop();
            }

            if (GUILayout.Button("Batch Import Folder...", EditorStyles.toolbarButton, GUILayout.Width(145f)))
            {
                BatchImportFromFolder(languages);
            }

            EditorGUILayout.EndHorizontal();

            // Add new key row
            EditorGUILayout.Space(4);
            EditorGUILayout.BeginHorizontal();
            GUILayout.Label("New Key:", GUILayout.Width(62f));
            _newKeyName = EditorGUILayout.TextField(_newKeyName);
            using (new EditorGUI.DisabledScope(string.IsNullOrWhiteSpace(_newKeyName)))
            {
                if (GUILayout.Button("+ Add Key", GUILayout.Width(90f)))
                {
                    string trimmed = _newKeyName.Trim();
                    Undo.RecordObject(_table, "Add Audio Key");
                    _table.GetOrCreateEntry(trimmed);
                    EditorUtility.SetDirty(_table);
                    _newKeyName = string.Empty;
                    GUI.FocusControl(null);
                }
            }
            EditorGUILayout.EndHorizontal();
        }

        private void DrawMatrixTable(List<string> languages)
        {
            const float keyWidth = 170f;
            const float cellWidth = 130f;

            // Column headers
            EditorGUILayout.BeginHorizontal(EditorStyles.toolbar);
            GUILayout.Label("Key / ID", EditorStyles.boldLabel, GUILayout.Width(keyWidth));
            GUILayout.Label("Fallback", EditorStyles.boldLabel, GUILayout.Width(cellWidth));
            for (int c = 0; c < languages.Count; c++)
            {
                GUILayout.Label(languages[c], EditorStyles.boldLabel, GUILayout.Width(cellWidth));
            }
            GUILayout.FlexibleSpace();
            EditorGUILayout.EndHorizontal();

            _scrollPos = EditorGUILayout.BeginScrollView(_scrollPos);

            if (_table.entries == null)
            {
                _table.entries = new List<LocalizedAudioEntry>();
            }

            int removeIndex = -1;

            for (int i = 0; i < _table.entries.Count; i++)
            {
                LocalizedAudioEntry entry = _table.entries[i];
                if (entry == null) continue;

                if (!string.IsNullOrEmpty(_searchFilter) &&
                    (string.IsNullOrEmpty(entry.key) ||
                     entry.key.IndexOf(_searchFilter, StringComparison.OrdinalIgnoreCase) < 0))
                {
                    continue;
                }

                if (_showMissingOnly && !HasMissingLanguage(entry, languages))
                {
                    continue;
                }

                EditorGUILayout.BeginHorizontal(EditorStyles.helpBox);

                // Key field
                EditorGUILayout.BeginVertical(GUILayout.Width(keyWidth));
                GUILayout.Space(2f);
                EditorGUI.BeginChangeCheck();
                string nextKey = EditorGUILayout.TextField(entry.key, GUILayout.Width(keyWidth - 8f));
                if (EditorGUI.EndChangeCheck())
                {
                    Undo.RecordObject(_table, "Rename Audio Key");
                    entry.key = nextKey;
                    EditorUtility.SetDirty(_table);
                }
                EditorGUILayout.EndVertical();

                // Fallback clip
                EditorGUI.BeginChangeCheck();
                AudioClip nextFallback = DrawClipCell(entry.fallbackClip, cellWidth, false);
                if (EditorGUI.EndChangeCheck())
                {
                    Undo.RecordObject(_table, "Change Fallback Clip");
                    entry.fallbackClip = nextFallback;
                    EditorUtility.SetDirty(_table);
                }

                // Language clip columns
                for (int c = 0; c < languages.Count; c++)
                {
                    string lang = languages[c];
                    AudioClip current = entry.GetExactClip(lang);

                    EditorGUI.BeginChangeCheck();
                    AudioClip nextClip = DrawClipCell(current, cellWidth, current == null);
                    if (EditorGUI.EndChangeCheck())
                    {
                        Undo.RecordObject(_table, "Change Localized Clip");
                        entry.SetClip(lang, nextClip);
                        EditorUtility.SetDirty(_table);
                    }
                }

                GUILayout.FlexibleSpace();

                EditorGUILayout.BeginVertical(GUILayout.Width(30f));
                GUILayout.Space(2f);
                if (GUILayout.Button("X", GUILayout.Width(26f), GUILayout.Height(18f)))
                {
                    removeIndex = i;
                }
                EditorGUILayout.EndVertical();

                EditorGUILayout.EndHorizontal();
            }

            if (removeIndex >= 0)
            {
                Undo.RecordObject(_table, "Delete Audio Key");
                _table.entries.RemoveAt(removeIndex);
                EditorUtility.SetDirty(_table);
            }

            EditorGUILayout.EndScrollView();
        }

        /// <summary>
        /// Draws one matrix cell: an AudioClip field (tinted red when missing) and a Play/Stop button.
        /// </summary>
        private static AudioClip DrawClipCell(AudioClip current, float cellWidth, bool highlightMissing)
        {
            EditorGUILayout.BeginVertical(GUILayout.Width(cellWidth));

            Color prevBg = GUI.backgroundColor;
            if (highlightMissing)
            {
                GUI.backgroundColor = new Color(1f, 0.55f, 0.55f, 1f);
            }

            AudioClip next = (AudioClip)EditorGUILayout.ObjectField(
                current, typeof(AudioClip), false, GUILayout.Width(cellWidth - 8f));
            GUI.backgroundColor = prevBg;

            if (EasyLocalizationAudioPreview.IsAvailable)
            {
                bool isPlaying = current != null && EasyLocalizationAudioPreview.CurrentClip == current;
                using (new EditorGUI.DisabledScope(current == null))
                {
                    if (GUILayout.Button(isPlaying ? "Stop" : "Play", EditorStyles.miniButton, GUILayout.Width(cellWidth - 8f)))
                    {
                        if (isPlaying)
                        {
                            EasyLocalizationAudioPreview.Stop();
                        }
                        else
                        {
                            EasyLocalizationAudioPreview.Play(current);
                        }
                    }
                }
            }

            EditorGUILayout.EndVertical();
            return next;
        }

        private void CreateNewAudioTable()
        {
            string path = EditorUtility.SaveFilePanelInProject(
                "Create EasyLocalization Audio Table",
                "EasyLocalizationAudioTable",
                "asset",
                "Choose where to save the new EasyLocalizationAudioTable.");

            if (string.IsNullOrEmpty(path))
            {
                return;
            }

            EasyLocalizationAudioTable newTable = CreateInstance<EasyLocalizationAudioTable>();
            AssetDatabase.CreateAsset(newTable, path);
            AssetDatabase.SaveAssets();

            _table = newTable;
            if (_config != null)
            {
                Undo.RecordObject(_config, "Add Audio Table to Config");
                if (_config.audioTables == null) _config.audioTables = new List<EasyLocalizationAudioTable>();
                if (!_config.audioTables.Contains(newTable))
                {
                    _config.audioTables.Add(newTable);
                }
                EditorUtility.SetDirty(_config);
                AssetDatabase.SaveAssets();
            }
        }

        private void BatchImportFromFolder(List<string> languages)
        {
            string absFolder = EditorUtility.OpenFolderPanel("Select Folder Containing Localized Audio Clips", Application.dataPath, "");
            if (string.IsNullOrEmpty(absFolder))
            {
                return;
            }

            string normalizedDataPath = Path.GetFullPath(Application.dataPath).Replace("\\", "/");
            string normalizedSelected = Path.GetFullPath(absFolder).Replace("\\", "/");

            if (!normalizedSelected.StartsWith(normalizedDataPath, StringComparison.OrdinalIgnoreCase))
            {
                EditorUtility.DisplayDialog(
                    "Invalid Folder",
                    "Please select a folder inside this Unity project's Assets/ directory.",
                    "OK");
                return;
            }

            string assetFolder = "Assets" + normalizedSelected.Substring(normalizedDataPath.Length);
            string[] guids = AssetDatabase.FindAssets("t:AudioClip", new[] { assetFolder });

            Undo.RecordObject(_table, "Batch Import Localized Audio");

            int importedCount = 0;
            for (int i = 0; i < guids.Length; i++)
            {
                string assetPath = AssetDatabase.GUIDToAssetPath(guids[i]);
                AudioClip clip = AssetDatabase.LoadAssetAtPath<AudioClip>(assetPath);
                if (clip == null) continue;

                string fileName = Path.GetFileNameWithoutExtension(assetPath);
                if (TrySplitKeyAndLanguage(fileName, languages, out string key, out string matchedLang))
                {
                    LocalizedAudioEntry entry = _table.GetOrCreateEntry(key);
                    entry.SetClip(matchedLang, clip);
                    if (entry.fallbackClip == null)
                    {
                        entry.fallbackClip = clip;
                    }
                    importedCount++;
                }
            }

            EditorUtility.SetDirty(_table);
            AssetDatabase.SaveAssets();

            EditorUtility.DisplayDialog(
                "Batch Import Complete",
                $"Imported {importedCount} clip(s) matching '<key>_<languageCode>' (e.g. welcome_en, welcome_ja, welcome_zh-CN).",
                "OK");
        }

        private static bool TrySplitKeyAndLanguage(
            string fileName,
            List<string> languages,
            out string key,
            out string matchedLang)
        {
            key = null;
            matchedLang = null;

            for (int i = 0; i < languages.Count; i++)
            {
                string lang = languages[i];
                string suffix = "_" + lang;
                if (fileName.Length > suffix.Length &&
                    fileName.EndsWith(suffix, StringComparison.OrdinalIgnoreCase))
                {
                    key = fileName.Substring(0, fileName.Length - suffix.Length);
                    matchedLang = lang;
                    return true;
                }
            }

            return false;
        }

        private static bool HasMissingLanguage(LocalizedAudioEntry entry, List<string> languages)
        {
            for (int i = 0; i < languages.Count; i++)
            {
                if (entry.GetExactClip(languages[i]) == null)
                {
                    return true;
                }
            }
            return false;
        }

        private List<string> GetLanguageCodes()
        {
            var list = new List<string>();
            if (_config != null && _config.languages != null)
            {
                for (int i = 0; i < _config.languages.Count; i++)
                {
                    if (_config.languages[i] != null && !string.IsNullOrEmpty(_config.languages[i].code))
                    {
                        list.Add(_config.languages[i].code);
                    }
                }
            }
            return list;
        }
    }
}

