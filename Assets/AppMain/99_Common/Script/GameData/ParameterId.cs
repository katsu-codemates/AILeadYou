using System;
using System.Collections.Generic;

namespace AILeadYou.GameData
{
    /// <summary>
    /// プレイヤーのパラメータ.
    /// Excel(イベント表の条件やシナリオの効果)でも、この名前をそのまま書く.
    /// 名前を変えると、Excelとセーブデータの名前も変える必要がある.
    /// </summary>
    public enum ParameterId
    {
        // 話題パラメータ(4つの合計が100).
        Entertainment,  // 芸能・エンタメ
        Incident,       // 事件・事故
        Politics,       // 政治・経済
        Technology,     // テクノロジー

        // 基本パラメータ(0〜200).
        Appearance,     // 魅力
        Toughness,      // 度胸
        Kindness,       // 優しさ
        Intelligence,   // 器用さ
        Stress,         // ストレス
        Addiction,      // スマホ依存度

        // 好感度(0〜200. 範囲はゲームバランスを決めるときに見直す).
        NajimiLovePoint,  // なじみ好感度
        SumiruLovePoint,  // 澄瑠好感度
        RikkaLovePoint,   // 律花好感度
        ReiLovePoint,     // 零好感度
    }

    public static class ParameterIds
    {
        public const float TopicMax = 100f;
        public const float BaseMax = 200f;
        public const float LovePointMax = 200f;

        static readonly ParameterId[] all = (ParameterId[])Enum.GetValues(typeof(ParameterId));

        /// <summary>すべてのパラメータ(定義順).</summary>
        public static IReadOnlyList<ParameterId> All => all;

        /// <summary>話題パラメータ(合計100)かどうか.</summary>
        public static bool IsTopic(ParameterId id)
        {
            return id == ParameterId.Entertainment || id == ParameterId.Incident
                || id == ParameterId.Politics || id == ParameterId.Technology;
        }

        /// <summary>好感度かどうか.</summary>
        public static bool IsLovePoint(ParameterId id)
        {
            return id == ParameterId.NajimiLovePoint || id == ParameterId.SumiruLovePoint
                || id == ParameterId.RikkaLovePoint || id == ParameterId.ReiLovePoint;
        }

        /// <summary>人間パラメータ・ストレス・スマホ依存度(PersonalChoice で参照できる6つ)かどうか.</summary>
        public static bool IsPersonal(ParameterId id) => !IsTopic(id) && !IsLovePoint(id);

        /// <summary>画面に出す名前(PersonalChoice で参照できる6つ. ほかはコードの名前のまま).</summary>
        public static string DisplayName(ParameterId id)
        {
            switch (id)
            {
                case ParameterId.Appearance: return "魅力";
                case ParameterId.Toughness: return "度胸";
                case ParameterId.Kindness: return "優しさ";
                case ParameterId.Intelligence: return "器用さ";
                case ParameterId.Stress: return "ストレス";
                case ParameterId.Addiction: return "スマホ依存度";
                default: return id.ToString();
            }
        }

        public static float Max(ParameterId id)
        {
            if (IsTopic(id)) return TopicMax;
            if (IsLovePoint(id)) return LovePointMax;
            return BaseMax;
        }

        /// <summary>
        /// Excelに書かれた名前からパラメータを引く. 大文字小文字も含めて完全に一致したときだけ成功する.
        /// </summary>
        public static bool TryParse(string name, out ParameterId id)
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
