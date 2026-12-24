using System.Text.RegularExpressions;

namespace AILeadYou.GameData
{
    /// <summary>
    /// フラグ名の決まり.
    /// ・半角英数字と _ だけを使う
    /// ・英字で始め、_ を続けたり最後に置いたりしない (例: Najimi_ContactExchanged, MetRikka, Club_Joined2)
    /// ・シナリオIDと同じ形(最後が _2桁の番号)にしない
    /// </summary>
    public static class FlagName
    {
        static readonly Regex Pattern = new Regex(@"^[A-Za-z][A-Za-z0-9]*(_[A-Za-z0-9]+)*$");

        public static bool IsValid(string name)
        {
            // シナリオIDと同じ形(最後が _2桁の番号)は、条件の中でシナリオIDと見分けられないので使えない.
            return !string.IsNullOrEmpty(name) && Pattern.IsMatch(name) && !AILeadYou.Csv.ScenarioId.IsValid(name);
        }

        /// <summary>決まりに合わない理由を返す(合っていれば null).</summary>
        public static string GetError(string name)
        {
            if (string.IsNullOrEmpty(name)) return "フラグ名が空です";
            if (IsValid(name)) return null;
            if (!Regex.IsMatch(name, @"^[A-Za-z0-9_]+$")) return $"フラグ名「{name}」に半角英数字と _ 以外の文字が含まれています";
            if (AILeadYou.Csv.ScenarioId.IsValid(name)) return $"フラグ名「{name}」はシナリオIDと同じ形(最後が _2桁の番号)なので使えません(例: {name}_Done)";
            return $"フラグ名「{name}」は英字で始め、_ を続けたり最後に置いたりしないでください(例: Najimi_ContactExchanged)";
        }
    }
}
