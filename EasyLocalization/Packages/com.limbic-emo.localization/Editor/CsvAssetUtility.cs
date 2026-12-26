using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace LimbicEmo.Localization.Editor
{
    /// <summary>
    /// Helper for reading and writing RFC 4180 CSV TextAssets in the Unity Editor.
    /// </summary>
    internal static class CsvAssetUtility
    {
        public static void LoadTable(TextAsset csvAsset, out List<string> headers, out List<List<string>> rows)
        {
            headers = new List<string>();
            rows = new List<List<string>>();

            if (csvAsset == null)
            {
                return;
            }

            List<string[]> parsed = CsvParser.Parse(csvAsset.text);
            if (parsed.Count == 0)
            {
                return;
            }

            string[] headerRow = parsed[0];
            for (int c = 0; c < headerRow.Length; c++)
            {
                headers.Add(headerRow[c].Trim());
            }

            for (int r = 1; r < parsed.Count; r++)
            {
                string[] rawRow = parsed[r];
                var row = new List<string>(headers.Count);
                for (int c = 0; c < headers.Count; c++)
                {
                    row.Add(c < rawRow.Length ? rawRow[c] : string.Empty);
                }
                rows.Add(row);
            }
        }

        public static bool SaveTable(TextAsset csvAsset, List<string> headers, List<List<string>> rows)
        {
            if (csvAsset == null)
            {
                return false;
            }

            string assetPath = AssetDatabase.GetAssetPath(csvAsset);
            if (string.IsNullOrEmpty(assetPath))
            {
                return false;
            }

            string content = Serialize(headers, rows);
            File.WriteAllText(assetPath, content, new UTF8Encoding(false));
            AssetDatabase.ImportAsset(assetPath);
            return true;
        }

        public static bool AppendOrUpdateKey(
            TextAsset csvAsset,
            string key,
            Dictionary<string, string> valuesByLang,
            List<string> expectedLanguages)
        {
            if (csvAsset == null || string.IsNullOrWhiteSpace(key))
            {
                return false;
            }

            LoadTable(csvAsset, out List<string> headers, out List<List<string>> rows);

            if (headers.Count == 0)
            {
                headers.Add("key");
            }

            if (expectedLanguages != null)
            {
                for (int i = 0; i < expectedLanguages.Count; i++)
                {
                    string lang = expectedLanguages[i];
                    if (string.IsNullOrEmpty(lang)) continue;
                    if (FindColumnIndex(headers, lang) < 0)
                    {
                        headers.Add(lang);
                    }
                }
            }

            // Ensure all existing rows match header width
            for (int r = 0; r < rows.Count; r++)
            {
                while (rows[r].Count < headers.Count)
                {
                    rows[r].Add(string.Empty);
                }
            }

            string trimmedKey = key.Trim();
            List<string> targetRow = null;
            for (int r = 0; r < rows.Count; r++)
            {
                if (rows[r].Count > 0 && string.Equals(rows[r][0].Trim(), trimmedKey, StringComparison.Ordinal))
                {
                    targetRow = rows[r];
                    break;
                }
            }

            if (targetRow == null)
            {
                targetRow = new List<string>(headers.Count);
                for (int c = 0; c < headers.Count; c++)
                {
                    targetRow.Add(string.Empty);
                }
                targetRow[0] = trimmedKey;
                rows.Add(targetRow);
            }

            if (valuesByLang != null)
            {
                for (int c = 1; c < headers.Count; c++)
                {
                    string lang = headers[c];
                    if (valuesByLang.TryGetValue(lang, out string val))
                    {
                        targetRow[c] = val ?? string.Empty;
                    }
                }
            }

            return SaveTable(csvAsset, headers, rows);
        }

        public static int FindColumnIndex(List<string> headers, string langCode)
        {
            for (int c = 1; c < headers.Count; c++)
            {
                if (string.Equals(headers[c], langCode, StringComparison.OrdinalIgnoreCase))
                {
                    return c;
                }
            }
            return -1;
        }

        public static string Serialize(List<string> headers, List<List<string>> rows)
        {
            var sb = new StringBuilder();
            AppendRow(sb, headers);
            for (int r = 0; r < rows.Count; r++)
            {
                AppendRow(sb, rows[r]);
            }
            return sb.ToString();
        }

        private static void AppendRow(StringBuilder sb, List<string> cells)
        {
            for (int c = 0; c < cells.Count; c++)
            {
                if (c > 0)
                {
                    sb.Append(',');
                }
                sb.Append(EscapeCell(cells[c] ?? string.Empty));
            }
            sb.Append('\n');
        }

        private static string EscapeCell(string value)
        {
            bool needsQuotes = value.IndexOfAny(new[] { ',', '"', '\r', '\n' }) >= 0;
            if (!needsQuotes)
            {
                return value;
            }

            return "\"" + value.Replace("\"", "\"\"") + "\"";
        }
    }
}

