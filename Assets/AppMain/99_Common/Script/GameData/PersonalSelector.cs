using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace AILeadYou.GameData
{
    /// <summary>
    /// 会話選択(PersonalChoice)の計算. Unityに依存しない.
    /// くじは使わず、ステータスが同じなら必ず同じ選択肢になる.
    ///
    /// ・比較条件(Option の中身が Appearance など): 値がいちばん大きいもの. 同点なら上の行
    /// ・上限条件(Option の中身が Toughness>=50 など): 上の行から見て、最初に満たしたもの.
    ///   どれも満たさなければ、中身が空の Option
    /// 1つの Choice で使えるのはどちらか一方だけ(ScenarioScript が読むときに確かめる).
    /// </summary>
    public static class PersonalSelector
    {
        /// <summary>選ばれる選択肢の番号(0始まり)を返す.</summary>
        public static int Pick(ChoiceNode choice, GameState state)
        {
            var options = choice.Options;

            int met = options.FindIndex(o => o.Threshold != null && o.Threshold.Matches(state));
            if (met >= 0) return met;

            int best = -1;
            for (int i = 0; i < options.Count; i++)
            {
                if (!options[i].Compared.HasValue) continue;
                if (best < 0 || state.GetParameter(options[i].Compared.Value) > state.GetParameter(options[best].Compared.Value)) best = i;
            }
            if (best >= 0) return best;

            return Math.Max(0, options.FindIndex(o => o.Threshold == null));
        }

        /// <summary>
        /// ボタンに出すステータス. 比較条件は「度胸 62」、上限条件は「度胸 62/50」(今の値/必要な値). 中身が空なら空.
        /// 今の値は切り捨てて出す(49.6 を 50 と出すと、50以上なのに選ばれないように見えるため).
        /// </summary>
        public static string StatusText(ChoiceOption option, GameState state)
        {
            if (option.Compared.HasValue) return NameAndValue(option.Compared.Value, state);
            if (option.Threshold != null)
                return $"{NameAndValue(option.Threshold.Parameter, state)}/{option.Threshold.Value.ToString(CultureInfo.InvariantCulture)}";
            return "";
        }

        static string NameAndValue(ParameterId id, GameState state) =>
            $"{ParameterIds.DisplayName(id)} {(int)Math.Floor(state.GetParameter(id))}";
    }
}
