using System;
using System.Collections.Generic;
using AILeadYou.Csv;

namespace AILeadYou.GameData
{
    /// <summary>
    /// 使ってよいフラグの一覧(ゲームデータ.xlsx の「フラグ」シート → Resources/GameData/Flags.csv).
    /// 列: フラグ名, 説明. 1行目は見出し.
    /// シナリオやイベント表に書いたフラグ名の誤字を見つけるために使う.
    /// </summary>
    public class FlagList
    {
        const int ColName = 0;
        const int ColDescription = 1;

        readonly Dictionary<string, string> descriptions = new Dictionary<string, string>(StringComparer.Ordinal);
        readonly List<string> names = new List<string>();

        /// <summary>一覧の順番どおりのフラグ名.</summary>
        public IReadOnlyList<string> Names => names;

        public bool Contains(string name) => name != null && descriptions.ContainsKey(name);

        public string GetDescription(string name)
        {
            return name != null && descriptions.TryGetValue(name, out var d) ? d : null;
        }

        /// <summary>
        /// シートやCSVの行から一覧を作る. 問題は errors に「n行目: …」の形で足す(行番号はExcelと同じ1始まり).
        /// 問題のある行は一覧に入れない.
        /// </summary>
        public static FlagList Parse(IList<string[]> rows, List<string> errors)
        {
            var list = new FlagList();
            if (rows == null) return list;

            // 1行目は見出し.
            for (int i = 1; i < rows.Count; i++)
            {
                var row = rows[i];
                if (CsvParser.IsEmptyRow(row)) continue;

                string name = Cell(row, ColName);
                string description = Cell(row, ColDescription);
                int line = i + 1;

                var error = FlagName.GetError(name);
                if (error != null)
                {
                    errors?.Add($"{line}行目: {error}");
                    continue;
                }

                // 大文字小文字だけ違う名前は紛らわしいので重複とみなす.
                string existing = list.FindIgnoreCase(name);
                if (existing != null)
                {
                    errors?.Add($"{line}行目: フラグ名「{name}」が重複しています(「{existing}」)");
                    continue;
                }

                list.names.Add(name);
                list.descriptions[name] = description;
            }
            return list;
        }

        /// <summary>CSVに書き出す行(見出しつき).</summary>
        public List<string[]> ToRows()
        {
            var rows = new List<string[]> { new[] { "フラグ名", "説明" } };
            foreach (var name in names) rows.Add(new[] { name, descriptions[name] });
            return rows;
        }

        string FindIgnoreCase(string name)
        {
            foreach (var n in names)
            {
                if (string.Equals(n, name, StringComparison.OrdinalIgnoreCase)) return n;
            }
            return null;
        }

        static string Cell(string[] row, int index)
        {
            return index < row.Length && row[index] != null ? row[index].Trim() : "";
        }
    }
}
