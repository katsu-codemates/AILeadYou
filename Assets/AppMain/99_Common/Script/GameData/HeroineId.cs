using System;
using System.Collections.Generic;

namespace AILeadYou.GameData
{
    /// <summary>
    /// ヒロイン. Excel(デートの表、イベント表の「相手」列)には、この名前をそのまま書く.
    /// </summary>
    public enum HeroineId
    {
        Najimi,  // 小山内なじみ
        Sumiru,  // 佐賀澄瑠
        Rikka,   // 法月律花
        Rei,     // 斎葉零
    }

    public static class HeroineIds
    {
        static readonly HeroineId[] all = (HeroineId[])Enum.GetValues(typeof(HeroineId));

        public static IReadOnlyList<HeroineId> All => all;

        /// <summary>画面に出す名前.</summary>
        public static string DisplayName(HeroineId id)
        {
            switch (id)
            {
                case HeroineId.Najimi: return "なじみ";
                case HeroineId.Sumiru: return "澄瑠";
                case HeroineId.Rikka: return "律花";
                case HeroineId.Rei: return "零";
                default: return id.ToString();
            }
        }

        /// <summary>そのヒロインの好感度.</summary>
        public static ParameterId LovePoint(HeroineId id)
        {
            switch (id)
            {
                case HeroineId.Najimi: return ParameterId.NajimiLovePoint;
                case HeroineId.Sumiru: return ParameterId.SumiruLovePoint;
                case HeroineId.Rikka: return ParameterId.RikkaLovePoint;
                default: return ParameterId.ReiLovePoint;
            }
        }

        /// <summary>Excelに書かれた名前から引く. 大文字小文字も含めて完全に一致したときだけ成功する.</summary>
        public static bool TryParse(string name, out HeroineId id)
        {
            foreach (var candidate in all)
            {
                if (string.Equals(candidate.ToString(), name, StringComparison.Ordinal))
                {
                    id = candidate;
                    return true;
                }
            }
            id = default;
            return false;
        }

        /// <summary>エラー表示用: 使える名前の一覧.</summary>
        public static string NameList => string.Join(", ", all);
    }
}
