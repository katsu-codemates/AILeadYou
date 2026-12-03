using System.Text.RegularExpressions;

namespace AILeadYou.Csv
{
    /// <summary>
    /// シナリオIDの決まり.
    /// シナリオID = Excelのシート名 = 書き出すCSVのファイル名.
    ///
    /// ・半角英数字と _ だけを使う
    /// ・「種類_番号」の形で、番号は2桁 (例: Test_01, Main_01, Najimi_02, WalkHome_Najimi_01)
    /// ・シート名が # で始まるシートはメモや下書きとして書き出さない
    /// </summary>
    public static class ScenarioId
    {
        /// <summary>書き出さないシートの印.</summary>
        public const string IgnoredSheetPrefix = "#";

        // 種類(英字で始まる英数字)を _ でつなぎ、最後に _ と2桁の番号.
        static readonly Regex Pattern = new Regex(@"^[A-Za-z][A-Za-z0-9]*(_[A-Za-z][A-Za-z0-9]*)*_[0-9]{2}$");

        public static bool IsIgnoredSheet(string sheetName)
        {
            return sheetName != null && sheetName.StartsWith(IgnoredSheetPrefix);
        }

        public static bool IsValid(string id)
        {
            return !string.IsNullOrEmpty(id) && Pattern.IsMatch(id);
        }

        /// <summary>
        /// 決まりに合わない理由を返す(合っていれば null).
        /// </summary>
        public static string GetError(string id)
        {
            if (string.IsNullOrEmpty(id)) return "シナリオIDが空です";
            if (IsValid(id)) return null;
            if (!Regex.IsMatch(id, @"^[A-Za-z0-9_]+$")) return $"「{id}」に半角英数字と _ 以外の文字が含まれています";
            return $"「{id}」は「種類_2桁の番号」の形になっていません(例: Main_01, WalkHome_Najimi_01)";
        }
    }
}
