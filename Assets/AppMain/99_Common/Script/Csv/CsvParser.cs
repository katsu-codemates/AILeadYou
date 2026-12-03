using System.Collections.Generic;
using System.Text;

namespace AILeadYou.Csv
{
    /// <summary>
    /// 標準的なCSV(RFC 4180)を読むクラス.
    /// ・セルは , で区切る
    /// ・" で囲んだセルの中では , や改行をそのまま書ける
    /// ・" で囲んだセルの中の "" は " 1文字として読む
    /// ・改行は \r\n / \n / \r のどれでもよい
    /// Unityに依存しないので、EditModeテストで確認できる.
    /// </summary>
    public static class CsvParser
    {
        /// <summary>
        /// CSVの文字列を行ごとのセルの配列にする.
        /// 末尾の空行は含めない.
        /// </summary>
        public static List<string[]> Parse(string text)
        {
            var rows = new List<string[]>();
            if (string.IsNullOrEmpty(text)) return rows;

            // 先頭のBOM(Excelの「CSV UTF-8」で付く)を外す.
            int i = 0;
            if (text[0] == '﻿') i = 1;

            var row = new List<string>();
            var cell = new StringBuilder();
            bool inQuotes = false;
            // 行の途中にいるか(最後の行が改行で終わっていない場合に使う).
            bool rowStarted = false;

            while (i < text.Length)
            {
                char c = text[i];

                if (inQuotes)
                {
                    if (c == '"')
                    {
                        // "" は " 1文字.
                        if (i + 1 < text.Length && text[i + 1] == '"')
                        {
                            cell.Append('"');
                            i += 2;
                            continue;
                        }
                        inQuotes = false;
                        i++;
                        continue;
                    }
                    cell.Append(c);
                    i++;
                    continue;
                }

                switch (c)
                {
                    case '"':
                        inQuotes = true;
                        rowStarted = true;
                        i++;
                        break;
                    case ',':
                        row.Add(cell.ToString());
                        cell.Clear();
                        rowStarted = true;
                        i++;
                        break;
                    case '\r':
                    case '\n':
                        row.Add(cell.ToString());
                        cell.Clear();
                        rows.Add(row.ToArray());
                        row.Clear();
                        rowStarted = false;
                        // \r\n は1つの改行.
                        if (c == '\r' && i + 1 < text.Length && text[i + 1] == '\n') i++;
                        i++;
                        break;
                    default:
                        cell.Append(c);
                        rowStarted = true;
                        i++;
                        break;
                }
            }

            // 改行で終わっていない最後の行.
            if (rowStarted || cell.Length > 0 || row.Count > 0)
            {
                row.Add(cell.ToString());
                rows.Add(row.ToArray());
            }

            // 末尾の空行(セルが1つで空)を取り除く.
            while (rows.Count > 0 && IsEmptyRow(rows[rows.Count - 1]))
            {
                rows.RemoveAt(rows.Count - 1);
            }

            return rows;
        }

        /// <summary>
        /// すべてのセルが空の行かどうか.
        /// </summary>
        public static bool IsEmptyRow(string[] row)
        {
            if (row == null) return true;
            foreach (var cell in row)
            {
                if (!string.IsNullOrEmpty(cell)) return false;
            }
            return true;
        }
    }
}
