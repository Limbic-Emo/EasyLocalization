using System;
using System.Collections.Generic;
using System.Text;

namespace LimbicEmo.Localization
{
    /// <summary>
    /// Lightweight RFC 4180 CSV parser supporting quoted fields, commas inside quotes,
    /// escaped quotes (""), and CRLF/LF line endings.
    /// </summary>
    public static class CsvParser
    {
        public static List<string[]> Parse(string csvText)
        {
            var rows = new List<string[]>();
            if (string.IsNullOrEmpty(csvText))
            {
                return rows;
            }

            // Strip UTF-8 BOM if present
            int startIndex = csvText[0] == '\uFEFF' ? 1 : 0;

            var currentRow = new List<string>();
            var field = new StringBuilder();
            bool inQuotes = false;

            for (int i = startIndex; i < csvText.Length; i++)
            {
                char c = csvText[i];

                if (inQuotes)
                {
                    if (c == '"')
                    {
                        if (i + 1 < csvText.Length && csvText[i + 1] == '"')
                        {
                            field.Append('"');
                            i++;
                        }
                        else
                        {
                            inQuotes = false;
                        }
                    }
                    else
                    {
                        field.Append(c);
                    }
                }
                else
                {
                    if (c == '"')
                    {
                        inQuotes = true;
                    }
                    else if (c == ',')
                    {
                        currentRow.Add(field.ToString());
                        field.Clear();
                    }
                    else if (c == '\r' || c == '\n')
                    {
                        if (c == '\r' && i + 1 < csvText.Length && csvText[i + 1] == '\n')
                        {
                            i++;
                        }

                        currentRow.Add(field.ToString());
                        field.Clear();

                        if (!IsBlankRow(currentRow))
                        {
                            rows.Add(currentRow.ToArray());
                        }
                        currentRow.Clear();
                    }
                    else
                    {
                        field.Append(c);
                    }
                }
            }

            if (field.Length > 0 || currentRow.Count > 0)
            {
                currentRow.Add(field.ToString());
                if (!IsBlankRow(currentRow))
                {
                    rows.Add(currentRow.ToArray());
                }
            }

            return rows;
        }

        private static bool IsBlankRow(List<string> row)
        {
            for (int i = 0; i < row.Count; i++)
            {
                if (!string.IsNullOrWhiteSpace(row[i]))
                {
                    return false;
                }
            }
            return true;
        }
    }
}

