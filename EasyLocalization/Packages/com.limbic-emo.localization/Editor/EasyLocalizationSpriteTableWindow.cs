using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace LimbicEmo.Localization.Editor
{
    /// <summary>
    /// Matrix-style Editor window for managing EasyLocalizationSpriteTable entries across all languages,
    /// highlighting missing sprites, and batch-importing sprites by naming convention (e.g. logo_en, logo_ja).
    /// </summary>
    public class EasyLocalizationSpriteTableWindow : EditorWindow
    {
        private EasyLocalizationConfig _config;
        private EasyLocalizationSpriteTable _table;
        private string _searchFilter = string.Empty;
        private string _newKeyName = string.Empty;
        private bool _showMissingOnly = false;
        private Vector2 _scrollPos;

        [MenuItem("Tools/EasyLocalization/Sprite Table Editor", false, 10)]
        public static void OpenWindow()
        {
            EasyLocalizationSpriteTableWindow window = GetWindow<EasyLocalizationSpriteTableWindow>("Sprite Table Editor");
            window.minSize = new Vector2(680f, 420f);
            window.Show();
        }

        private void OnEnable()
        {
            AutoResolveAssets();
        }

        private void AutoResolveAssets()
        {
            if (_config == null)
            {
                _config = EasyLocalizationUITextEditor.FindActiveConfig();
            }

            if (_table == null && _config != null && _config.spriteTables != null)
            {
                for (int i = 0; i < _config.spriteTables.Count; i++)
                {
                    if (_config.spriteTables[i] != null)
                    {
                        _table = _config.spriteTables[i];
                        break;
                    }
                }
            }

            if (_table == null)
            {
                string[] guids = AssetDatabase.FindAssets("t:EasyLocalizationSpriteTable");
                if (guids.Length > 0)
                {
                    _table = AssetDatabase.LoadAssetAtPath<EasyLocalizationSpriteTable>(AssetDatabase.GUIDToAssetPath(guids[0]));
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
                    "Assign an existing EasyLocalizationSpriteTable above or click 'New Sprite Table' to create one.",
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
            if (_config != null && _table != null && (_config.spriteTables == null || !_config.spriteTables.Contains(_table)))
            {
                if (GUILayout.Button("Link Table to Config", GUILayout.Width(145f)))
                {
                    Undo.RecordObject(_config, "Link Sprite Table");
                    if (_config.spriteTables == null) _config.spriteTables = new List<EasyLocalizationSpriteTable>();
                    _config.spriteTables.Add(_table);
                    EditorUtility.SetDirty(_config);
                    AssetDatabase.SaveAssets();
                }
            }
            EditorGUILayout.EndHorizontal();

            EditorGUILayout.BeginHorizontal();
            _table = (EasyLocalizationSpriteTable)EditorGUILayout.ObjectField("Sprite Table", _table, typeof(EasyLocalizationSpriteTable), false);
            if (GUILayout.Button("New Sprite Table", GUILayout.Width(130f)))
            {
                CreateNewSpriteTable();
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
                    Undo.RecordObject(_table, "Add Sprite Key");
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
            const float cellWidth = 86f;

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
                _table.entries = new List<LocalizedSpriteEntry>();
            }

            int removeIndex = -1;

            for (int i = 0; i < _table.entries.Count; i++)
            {
                LocalizedSpriteEntry entry = _table.entries[i];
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
                GUILayout.Space(16f);
                EditorGUI.BeginChangeCheck();
                string nextKey = EditorGUILayout.TextField(entry.key, GUILayout.Width(keyWidth - 8f));
                if (EditorGUI.EndChangeCheck())
                {
                    Undo.RecordObject(_table, "Rename Sprite Key");
                    entry.key = nextKey;
                    EditorUtility.SetDirty(_table);
                }
                EditorGUILayout.EndVertical();

                // Fallback sprite
                EditorGUI.BeginChangeCheck();
                Sprite nextFallback = (Sprite)EditorGUILayout.ObjectField(
                    entry.fallbackSprite, typeof(Sprite), false, GUILayout.Width(64f), GUILayout.Height(64f));
                if (EditorGUI.EndChangeCheck())
                {
                    Undo.RecordObject(_table, "Change Fallback Sprite");
                    entry.fallbackSprite = nextFallback;
                    EditorUtility.SetDirty(_table);
                }
                GUILayout.Space(cellWidth - 68f);

                // Language sprite columns
                for (int c = 0; c < languages.Count; c++)
                {
                    string lang = languages[c];
                    Sprite current = entry.GetExactSprite(lang);

                    Color prevBg = GUI.backgroundColor;
                    if (current == null)
                    {
                        GUI.backgroundColor = new Color(1f, 0.55f, 0.55f, 1f);
                    }

                    EditorGUI.BeginChangeCheck();
                    Sprite nextSprite = (Sprite)EditorGUILayout.ObjectField(
                        current, typeof(Sprite), false, GUILayout.Width(64f), GUILayout.Height(64f));
                    GUI.backgroundColor = prevBg;

                    if (EditorGUI.EndChangeCheck())
                    {
                        Undo.RecordObject(_table, "Change Localized Sprite");
                        entry.SetSprite(lang, nextSprite);
                        EditorUtility.SetDirty(_table);
                    }

                    GUILayout.Space(cellWidth - 68f);
                }

                GUILayout.FlexibleSpace();

                EditorGUILayout.BeginVertical(GUILayout.Width(30f));
                GUILayout.Space(20f);
                if (GUILayout.Button("X", GUILayout.Width(26f), GUILayout.Height(24f)))
                {
                    removeIndex = i;
                }
                EditorGUILayout.EndVertical();

                EditorGUILayout.EndHorizontal();
            }

            if (removeIndex >= 0)
            {
                Undo.RecordObject(_table, "Delete Sprite Key");
                _table.entries.RemoveAt(removeIndex);
                EditorUtility.SetDirty(_table);
            }

            EditorGUILayout.EndScrollView();
        }

        private void CreateNewSpriteTable()
        {
            string path = EditorUtility.SaveFilePanelInProject(
                "Create EasyLocalization Sprite Table",
                "EasyLocalizationSpriteTable",
                "asset",
                "Choose where to save the new EasyLocalizationSpriteTable.");

            if (string.IsNullOrEmpty(path))
            {
                return;
            }

            EasyLocalizationSpriteTable newTable = CreateInstance<EasyLocalizationSpriteTable>();
            AssetDatabase.CreateAsset(newTable, path);
            AssetDatabase.SaveAssets();

            _table = newTable;
            if (_config != null)
            {
                Undo.RecordObject(_config, "Add Sprite Table to Config");
                if (_config.spriteTables == null) _config.spriteTables = new List<EasyLocalizationSpriteTable>();
                if (!_config.spriteTables.Contains(newTable))
                {
                    _config.spriteTables.Add(newTable);
                }
                EditorUtility.SetDirty(_config);
                AssetDatabase.SaveAssets();
            }
        }

        private void BatchImportFromFolder(List<string> languages)
        {
            string absFolder = EditorUtility.OpenFolderPanel("Select Folder Containing Localized Sprites", Application.dataPath, "");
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
            string[] guids = AssetDatabase.FindAssets("t:Sprite", new[] { assetFolder });

            Undo.RecordObject(_table, "Batch Import Localized Sprites");

            int importedCount = 0;
            for (int i = 0; i < guids.Length; i++)
            {
                string assetPath = AssetDatabase.GUIDToAssetPath(guids[i]);
                Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
                if (sprite == null) continue;

                string fileName = Path.GetFileNameWithoutExtension(assetPath);
                if (TrySplitKeyAndLanguage(fileName, languages, out string key, out string matchedLang))
                {
                    LocalizedSpriteEntry entry = _table.GetOrCreateEntry(key);
                    entry.SetSprite(matchedLang, sprite);
                    if (entry.fallbackSprite == null)
                    {
                        entry.fallbackSprite = sprite;
                    }
                    importedCount++;
                }
            }

            EditorUtility.SetDirty(_table);
            AssetDatabase.SaveAssets();

            EditorUtility.DisplayDialog(
                "Batch Import Complete",
                $"Imported {importedCount} sprite(s) matching '<key>_<languageCode>' (e.g. logo_en, logo_ja, logo_zh-CN).",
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

        private static bool HasMissingLanguage(LocalizedSpriteEntry entry, List<string> languages)
        {
            for (int i = 0; i < languages.Count; i++)
            {
                if (entry.GetExactSprite(languages[i]) == null)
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

