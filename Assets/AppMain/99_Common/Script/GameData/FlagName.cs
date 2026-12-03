using System.Text.RegularExpressions;

namespace AILeadYou.GameData
{
    /// <summary>
    /// フラグ名の決まり.
    /// ・半角英数字と _ だけを使う
    /// ・英字で始め、_ を続けたり最後に置いたりしない (例: Najimi_ContactExchanged, MetRikka, Club_Joined2)
    /// </summary>
    public static class FlagName
    {
        static readonly Regex Pattern = new Regex(@"^[A-Za-z][A-Za-z0-9]*(_[A-Za-z0-9]+)*$");

        public static bool IsValid(string name)
        {
            return !string.IsNullOrEmpty(name) && Pattern.IsMatch(name);
        }

        /// <summary>決まりに合わない理由を返す(合っていれば null).</summary>
        public static string GetError(string name)
        {
            if (string.IsNullOrEmpty(name)) return "フラグ名が空です";
            if (IsValid(name)) return null;
            if (!Regex.IsMatch(name, @"^[A-Za-z0-9_]+$")) return $"フラグ名「{name}」に半角英数字と _ 以外の文字が含まれています";
            return $"フラグ名「{name}」は英字で始め、_ を続けたり最後に置いたりしないでください(例: Najimi_ContactExchanged)";
        }
    }
}
