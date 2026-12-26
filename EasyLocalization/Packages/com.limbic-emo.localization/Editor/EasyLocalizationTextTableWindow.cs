using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace LimbicEmo.Localization.Editor
{
    /// <summary>
    /// Matrix-style Editor window for editing localization CSV TextAssets directly inside Unity,
    /// highlighting empty/missing translations and keeping CSV files compatible with Excel / Sheets.
    /// </summary>
    public class EasyLocalizationTextTableWindow : EditorWindow
    {
        private EasyLocalizationConfig _config;
        private TextAsset _csvAsset;
        private List<string> _headers = new List<string>();
        private List<List<string>> _rows = new List<List<string>>();

        private string _searchFilter = string.Empty;
        private string _newKeyName = string.Empty;
        private bool _showMissingOnly = false;
        private bool _isDirty = false;
        private Vector2 _scrollPos;

        [MenuItem("Tools/EasyLocalization/Text Table Editor", false, 9)]
        public static void OpenWindow()
        {
            OpenWindow(null);
        }

        public static void OpenWindow(string focusKey)
        {
            EasyLocalizationTextTableWindow window = GetWindow<EasyLocalizationTextTableWindow>("Text Table Editor");
            window.minSize = new Vector2(720f, 440f);
            if (!string.IsNullOrEmpty(focusKey))
            {
                window._searchFilter = focusKey;
            }
            window.Show();
        }

        private void OnEnable()
        {
            AutoResolveAssets();
            ReloadFromAsset();
        }

        private void AutoResolveAssets()
        {
            if (_config == null)
            {
                _config = EasyLocalizationUITextEditor.FindActiveConfig();
            }

            if (_csvAsset == null && _config != null && _config.csvTables != null)
            {
                for (int i = 0; i < _config.csvTables.Count; i++)
                {
                    if (_config.csvTables[i] != null)
                    {
                        _csvAsset = _config.csvTables[i];
                        break;
                    }
                }
            }
        }

        private void ReloadFromAsset()
        {
            _isDirty = false;
            if (_csvAsset == null)
            {
                _headers.Clear();
                _rows.Clear();
                return;
            }

            CsvAssetUtility.LoadTable(_csvAsset, out _headers, out _rows);
            if (_headers.Count == 0)
            {
                _headers.Add("key");
            }
        }

        private void OnGUI()
        {
            titleContent.text = _isDirty ? "Text Table Editor*" : "Text Table Editor";

            DrawHeaderBar();

            if (_csvAsset == null)
            {
                EditorGUILayout.Space(12);
                EditorGUILayout.HelpBox(
                    "Assign an existing CSV TextAsset above or click 'New CSV Table' to create one.",
                    MessageType.Info);
                return;
            }

            DrawToolbar();
            EditorGUILayout.Space(4);
            DrawAddKeyRow();
            EditorGUILayout.Space(6);
            DrawMatrixTable();
        }

        private void DrawHeaderBar()
        {
            EditorGUILayout.BeginVertical(EditorStyles.helpBox);

            EditorGUILayout.BeginHorizontal();
            _config = (EasyLocalizationConfig)EditorGUILayout.ObjectField("EasyLocalization Config", _config, typeof(EasyLocalizationConfig), false);
            if (_config != null && _csvAsset != null && (_config.csvTables == null || !_config.csvTables.Contains(_csvAsset)))
            {
                if (GUILayout.Button("Link CSV to Config", GUILayout.Width(140f)))
                {
                    Undo.RecordObject(_config, "Link CSV Table");
                    if (_config.csvTables == null) _config.csvTables = new List<TextAsset>();
                    _config.csvTables.Add(_csvAsset);
                    EditorUtility.SetDirty(_config);
                    AssetDatabase.SaveAssets();
                }
            }
            EditorGUILayout.EndHorizontal();

            EditorGUILayout.BeginHorizontal();
            EditorGUI.BeginChangeCheck();
            TextAsset nextCsv = (TextAsset)EditorGUILayout.ObjectField("CSV Table", _csvAsset, typeof(TextAsset), false);
            if (EditorGUI.EndChangeCheck())
            {
                if (!_isDirty || EditorUtility.DisplayDialog("Unsaved Changes", "Discard unsaved changes and switch CSV table?", "Discard", "Cancel"))
                {
                    _csvAsset = nextCsv;
                    ReloadFromAsset();
                }
            }

            if (GUILayout.Button("New CSV Table", GUILayout.Width(115f)))
            {
                CreateNewCsvTable();
            }

            if (_config != null && _csvAsset != null && GUILayout.Button("Sync Languages", GUILayout.Width(115f)))
            {
                SyncLanguageColumnsFromConfig();
            }
            EditorGUILayout.EndHorizontal();

            EditorGUILayout.EndVertical();
        }

        private void DrawToolbar()
        {
            EditorGUILayout.BeginHorizontal(EditorStyles.toolbar);

            GUILayout.Label("Search:", GUILayout.Width(50f));
            _searchFilter = EditorGUILayout.TextField(_searchFilter, EditorStyles.toolbarSearchField, GUILayout.MinWidth(160f));
            _showMissingOnly = GUILayout.Toggle(_showMissingOnly, "Missing Only", EditorStyles.toolbarButton, GUILayout.Width(95f));

            GUILayout.FlexibleSpace();

            if (GUILayout.Button("Reload", EditorStyles.toolbarButton, GUILayout.Width(65f)))
            {
                if (!_isDirty || EditorUtility.DisplayDialog("Reload CSV", "Discard unsaved edits and reload from disk?", "Reload", "Cancel"))
                {
                    ReloadFromAsset();
                }
            }

            Color prevBg = GUI.backgroundColor;
            if (_isDirty)
            {
                GUI.backgroundColor = new Color(0.45f, 0.90f, 0.55f, 1f);
            }

            if (GUILayout.Button(_isDirty ? "Save CSV*" : "Save CSV", EditorStyles.toolbarButton, GUILayout.Width(90f)))
            {
                SaveToAsset();
            }
            GUI.backgroundColor = prevBg;

            EditorGUILayout.EndHorizontal();
        }

        private void DrawAddKeyRow()
        {
            EditorGUILayout.BeginHorizontal();
            GUILayout.Label("New Key:", GUILayout.Width(62f));
            _newKeyName = EditorGUILayout.TextField(_newKeyName);
            using (new EditorGUI.DisabledScope(string.IsNullOrWhiteSpace(_newKeyName)))
            {
                if (GUILayout.Button("+ Add Key", GUILayout.Width(90f)))
                {
                    AddNewKey(_newKeyName.Trim());
                }
            }
            EditorGUILayout.EndHorizontal();
        }

        private void DrawMatrixTable()
        {
            int langCount = Math.Max(0, _headers.Count - 1);
            if (langCount == 0)
            {
                EditorGUILayout.HelpBox("This CSV has no language columns yet. Click 'Sync Languages' to add columns from EasyLocalizationConfig.", MessageType.Warning);
                return;
            }

            const float keyWidth = 170f;
            const float deleteWidth = 30f;
            float availableForLangs = Mathf.Max(320f, position.width - keyWidth - deleteWidth - 48f);
            float colWidth = Mathf.Max(140f, availableForLangs / langCount);

            // Column headers
            EditorGUILayout.BeginHorizontal(EditorStyles.toolbar);
            GUILayout.Label("Key", EditorStyles.boldLabel, GUILayout.Width(keyWidth));
            for (int c = 1; c < _headers.Count; c++)
            {
                GUILayout.Label(_headers[c], EditorStyles.boldLabel, GUILayout.Width(colWidth));
            }
            GUILayout.Space(deleteWidth);
            EditorGUILayout.EndHorizontal();

            _scrollPos = EditorGUILayout.BeginScrollView(_scrollPos);

            int removeIndex = -1;
            GUIStyle areaStyle = new GUIStyle(EditorStyles.textArea) { wordWrap = true };

            for (int r = 0; r < _rows.Count; r++)
            {
                List<string> row = _rows[r];
                while (row.Count < _headers.Count)
                {
                    row.Add(string.Empty);
                }

                if (!MatchesSearch(row))
                {
                    continue;
                }

                if (_showMissingOnly && !HasEmptyCell(row))
                {
                    continue;
                }

                EditorGUILayout.BeginHorizontal(EditorStyles.helpBox);

                // Key cell
                EditorGUI.BeginChangeCheck();
                string nextKey = EditorGUILayout.TextField(row[0], GUILayout.Width(keyWidth - 6f));
                if (EditorGUI.EndChangeCheck())
                {
                    row[0] = nextKey;
                    _isDirty = true;
                }

                // Language text cells
                for (int c = 1; c < _headers.Count; c++)
                {
                    Color prevBg = GUI.backgroundColor;
                    if (string.IsNullOrEmpty(row[c]))
                    {
                        GUI.backgroundColor = new Color(1f, 0.58f, 0.58f, 1f);
                    }

                    EditorGUI.BeginChangeCheck();
                    string nextVal = EditorGUILayout.TextArea(row[c], areaStyle, GUILayout.Width(colWidth - 4f), GUILayout.MinHeight(24f));
                    GUI.backgroundColor = prevBg;

                    if (EditorGUI.EndChangeCheck())
                    {
                        row[c] = nextVal;
                        _isDirty = true;
                    }
                }

                if (GUILayout.Button("X", GUILayout.Width(26f), GUILayout.Height(22f)))
                {
                    removeIndex = r;
                }

                EditorGUILayout.EndHorizontal();
            }

            if (removeIndex >= 0)
            {
                _rows.RemoveAt(removeIndex);
                _isDirty = true;
            }

            EditorGUILayout.EndScrollView();
        }

        private void AddNewKey(string key)
        {
            for (int r = 0; r < _rows.Count; r++)
            {
                if (_rows[r].Count > 0 && string.Equals(_rows[r][0].Trim(), key, StringComparison.Ordinal))
                {
                    EditorUtility.DisplayDialog("Duplicate Key", $"Key '{key}' already exists in this CSV table.", "OK");
                    return;
                }
            }

            var newRow = new List<string>(_headers.Count) { key };
            for (int c = 1; c < _headers.Count; c++)
            {
                newRow.Add(string.Empty);
            }
            _rows.Add(newRow);
            _newKeyName = string.Empty;
            _isDirty = true;
            GUI.FocusControl(null);
        }

        private void SyncLanguageColumnsFromConfig()
        {
            if (_config == null || _config.languages == null)
            {
                return;
            }

            if (_headers.Count == 0)
            {
                _headers.Add("key");
            }

            bool added = false;
            for (int i = 0; i < _config.languages.Count; i++)
            {
                string code = _config.languages[i]?.code;
                if (string.IsNullOrEmpty(code)) continue;
                if (CsvAssetUtility.FindColumnIndex(_headers, code) < 0)
                {
                    _headers.Add(code);
                    added = true;
                }
            }

            if (added)
            {
                for (int r = 0; r < _rows.Count; r++)
                {
                    while (_rows[r].Count < _headers.Count)
                    {
                        _rows[r].Add(string.Empty);
                    }
                }
                _isDirty = true;
            }
        }

        private void SaveToAsset()
        {
            if (CsvAssetUtility.SaveTable(_csvAsset, _headers, _rows))
            {
                _isDirty = false;
                ShowNotification(new GUIContent("Saved CSV!"));
            }
        }

        private void CreateNewCsvTable()
        {
            string path = EditorUtility.SaveFilePanelInProject(
                "Create EasyLocalization CSV Table",
                "localizationTable",
                "csv",
                "Choose where to save the new CSV localization table.");

            if (string.IsNullOrEmpty(path))
            {
                return;
            }

            var headers = new List<string> { "key" };
            if (_config != null && _config.languages != null && _config.languages.Count > 0)
            {
                for (int i = 0; i < _config.languages.Count; i++)
                {
                    if (_config.languages[i] != null && !string.IsNullOrEmpty(_config.languages[i].code))
                    {
                        headers.Add(_config.languages[i].code);
                    }
                }
            }
            else
            {
                headers.Add("en");
                headers.Add("ja");
                headers.Add("zh-CN");
            }

            File.WriteAllText(path, string.Join(",", headers) + "\n", new UTF8Encoding(false));
            AssetDatabase.ImportAsset(path);
            TextAsset newCsv = AssetDatabase.LoadAssetAtPath<TextAsset>(path);

            _csvAsset = newCsv;
            ReloadFromAsset();

            if (_config != null && newCsv != null)
            {
                Undo.RecordObject(_config, "Add CSV Table to Config");
                if (_config.csvTables == null) _config.csvTables = new List<TextAsset>();
                if (!_config.csvTables.Contains(newCsv))
                {
                    _config.csvTables.Add(newCsv);
                }
                EditorUtility.SetDirty(_config);
                AssetDatabase.SaveAssets();
            }
        }

        private bool MatchesSearch(List<string> row)
        {
            if (string.IsNullOrEmpty(_searchFilter))
            {
                return true;
            }

            for (int c = 0; c < row.Count; c++)
            {
                if (!string.IsNullOrEmpty(row[c]) &&
                    row[c].IndexOf(_searchFilter, StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    return true;
                }
            }
            return false;
        }

        private static bool HasEmptyCell(List<string> row)
        {
            for (int c = 1; c < row.Count; c++)
            {
                if (string.IsNullOrWhiteSpace(row[c]))
                {
                    return true;
                }
            }
            return false;
        }
    }
}

