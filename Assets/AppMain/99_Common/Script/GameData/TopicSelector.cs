using System;
using System.Collections.Generic;
using System.Linq;

namespace AILeadYou.GameData
{
    /// <summary>
    /// 話題提供(TopicChoice)の計算. Unityに依存しない.
    ///
    /// 1. 4つの話題を、話題パラメータの値を確率にして1つ選ぶ(合計100. すべて0なら同じ確率)
    /// 2. 「話題」シートのうち、その話題で、相手が同じか空で、条件がそろった行を集める
    /// 3. 優先度がいちばん大きいものだけにしぼり、前回呼んだものは(ほかにあれば)外す
    /// 4. 確率の列を重みにして1つ選ぶ(確率が空なら100. 0 の行は選ばない)
    /// 乱数は日付とシナリオと行から決まるので、同じ日にやり直しても同じ結果になる.
    /// </summary>
    public static class TopicSelector
    {
        /// <summary>選択肢の話題ごとの確率(%. 合計100). 順番は選択肢と同じ.</summary>
        public static float[] Percentages(ChoiceNode choice, GameState state)
        {
            var weights = choice.Options.Select(o => o.Topic.HasValue ? Math.Max(0f, state.GetParameter(o.Topic.Value)) : 0f).ToArray();
            float total = weights.Sum();
            if (total <= 0.0001f) return weights.Select(_ => 100f / weights.Length).ToArray();
            return weights.Select(w => w * 100f / total).ToArray();
        }

        /// <summary>話題を1つ選び、選択肢の番号を返す.</summary>
        public static int PickTopic(ChoiceNode choice, GameState state, Random random)
        {
            var percentages = Percentages(choice, state);
            double roll = random.NextDouble() * 100.0;
            double sum = 0;
            for (int i = 0; i < percentages.Length; i++)
            {
                sum += percentages[i];
                if (roll < sum && percentages[i] > 0) return i;
            }
            // 丸めの誤差で最後まで来たら、確率のある最後の話題.
            for (int i = percentages.Length - 1; i >= 0; i--)
                if (percentages[i] > 0) return i;
            return 0;
        }

        /// <summary>その話題で呼べるシナリオの候補(条件がそろったもの. 優先度でしぼる前).</summary>
        public static List<GameEvent> Candidates(EventTable topics, GameState state, ParameterId topic, HeroineId? heroine, EventContext context)
        {
            if (topics == null || state == null || context == null) return new List<GameEvent>();
            var ctx = new EventContext
            {
                Date = context.Date,
                IsHoliday = context.IsHoliday,
                IsPublicHoliday = context.IsPublicHoliday,
                Heroine = heroine,
            };
            return topics.Events
                .Where(e => e.Topic == topic && (!e.Heroine.HasValue || e.Heroine == heroine))
                .Where(e => EventSelector.IsAvailable(topics, e, state, ctx))
                .ToList();
        }

        /// <summary>呼ぶシナリオを1つ選ぶ(なければ null). 選んだものを「最後に呼んだ」として記録する.</summary>
        public static GameEvent SelectScenario(EventTable topics, GameState state, ParameterId topic, HeroineId? heroine,
                                               EventContext context, Random random)
        {
            var candidates = Candidates(topics, state, topic, heroine, context).Where(e => e.Probability > 0).ToList();
            if (candidates.Count == 0) return null;

            int top = candidates.Max(e => e.Priority);
            candidates = candidates.Where(e => e.Priority == top).ToList();

            string last = state.GetLastTopicScenario(heroine, topic);
            if (candidates.Count > 1 && last != null) candidates = candidates.Where(e => e.ScenarioId != last).ToList();

            int total = candidates.Sum(e => e.Probability);
            int roll = random.Next(total);
            GameEvent picked = candidates[candidates.Count - 1];
            foreach (var e in candidates)
            {
                if (roll < e.Probability)
                {
                    picked = e;
                    break;
                }
                roll -= e.Probability;
            }
            state.SetLastTopicScenario(heroine, topic, picked.ScenarioId);
            return picked;
        }

        /// <summary>
        /// 書き出しのときの確認: シナリオの TopicChoice ごとに、4つの話題それぞれに
        /// 「話題」シートの行(相手が同じか空)が1つ以上あるか. 足りなければ errors に足す.
        /// (条件がそろうかはゲーム中でないと分からないので、行があるかだけを見る)
        /// </summary>
        public static void CheckCoverage(string scenarioId, ScenarioScript script, EventTable topics, List<string> errors)
        {
            if (script == null || topics == null) return;
            foreach (var choice in script.AllNodes().OfType<ChoiceNode>().Where(c => c.Kind == ChoiceKind.TopicChoice))
            {
                foreach (var topic in ParameterIds.All.Where(ParameterIds.IsTopic))
                {
                    bool any = topics.Events.Any(e => e.Topic == topic && (!e.Heroine.HasValue || e.Heroine == choice.Heroine));
                    if (!any)
                    {
                        string who = choice.Heroine.HasValue ? $"相手 {choice.Heroine.Value}(または空)" : "相手が空";
                        errors?.Add($"{scenarioId} {choice.Row}行目: TopicChoice の話題 {topic} で呼べるシナリオが「話題」シートにありません({who}・話題 {topic} の行を足してください)");
                    }
                }
            }
        }

        /// <summary>日付とシナリオと行から決まる乱数(話題のくじとシナリオ選びで別の数を使う).</summary>
        public static Random RandomFor(DateTime date, string scenarioId, int row, int salt)
        {
            int seed = date.Year * 10000 + date.Month * 100 + date.Day;
            int h = 17;
            foreach (char c in scenarioId ?? "") h = unchecked(h * 31 + c);
            return new Random(unchecked(seed * 41 + h * 7 + row * 13 + salt));
        }
    }
}
