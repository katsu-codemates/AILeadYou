using System;
using System.Collections.Generic;
using System.Linq;

namespace AILeadYou.GameData
{
    /// <summary>
    /// イベント表とゲームの状態から、今起こすイベントを選ぶ.
    ///
    /// 1. 指定したタイミングのイベントのうち、確率以外の条件がすべてそろったものを集める
    ///    (AfterSchool は土日祝には起きない. 「場所」を書いたイベントはその場所でだけ、
    ///    「相手」を書いた Date のイベントはそのヒロインとのデートでだけ起きる)
    /// 2. 優先度の大きい順(同じなら表の上の行から)に、確率でくじを引く
    /// 3. 最初に当たった1つを返す(なければ null)
    /// </summary>
    public static class EventSelector
    {
        /// <summary>
        /// 今起こすイベントを選ぶ(場所や祝日を使わないとき用の短い書き方).
        /// </summary>
        /// <param name="isHoliday">その日が土日祝か(曜日の Weekday / Holiday に使う)</param>
        /// <param name="random">確率のくじに使う. null なら日付とタイミングから決まる乱数を使う</param>
        public static GameEvent Select(EventTable table, GameState state, EventTiming timing, DateTime date,
                                       bool isHoliday, Random random = null)
        {
            return Select(table, state, timing, new EventContext { Date = date, IsHoliday = isHoliday }, random);
        }

        /// <summary>
        /// 今起こすイベントを選ぶ.
        /// </summary>
        /// <param name="random">確率のくじに使う. null なら日付とタイミングから決まる乱数を使う</param>
        public static GameEvent Select(EventTable table, GameState state, EventTiming timing, EventContext context,
                                       Random random = null)
        {
            if (table == null || state == null || context == null) return null;
            random = random ?? RandomFor(context.Date, timing);

            var candidates = table.Events
                .Where(e => e.Timing == timing && IsAvailable(table, e, state, context))
                .OrderByDescending(e => e.Priority)
                .ThenBy(e => e.Row);

            foreach (var ev in candidates)
            {
                // 100%なら乱数を使わない(くじの順番がずれないように).
                if (ev.Probability >= 100) return ev;
                if (ev.Probability > 0 && random.Next(100) < ev.Probability) return ev;
            }
            return null;
        }

        /// <summary>
        /// 確率以外の条件がすべてそろっているか.
        /// </summary>
        public static bool IsAvailable(EventTable table, GameEvent ev, GameState state, DateTime date, bool isHoliday)
        {
            return IsAvailable(table, ev, state, new EventContext { Date = date, IsHoliday = isHoliday });
        }

        /// <summary>
        /// 確率以外の条件がすべてそろっているか.
        /// </summary>
        public static bool IsAvailable(EventTable table, GameEvent ev, GameState state, EventContext context)
        {
            var date = context.Date.Date;

            // 放課後は学校のある日だけ.
            if (ev.Timing == EventTiming.AfterSchool && context.IsHoliday) return false;

            if (ev.Heroine.HasValue && ev.Heroine != context.Heroine) return false;
            if (ev.Places.Count > 0 && (context.Place == null || !ev.Places.Contains(context.Place.Value))) return false;
            if (ev.Dates != null && !ev.Dates.Contains(date)) return false;
            if (ev.Days != null && !ev.Days.Matches(date, context.IsHoliday, context.IsPublicHoliday)) return false;

            if (ev.MaxCount > 0 && state.GetScenarioFinishCount(ev.ScenarioId) >= ev.MaxCount) return false;

            foreach (var id in ev.RequiredScenarios)
                if (!state.IsScenarioFinished(id)) return false;
            foreach (var flag in ev.RequiredFlags)
                if (!state.HasFlag(flag)) return false;
            foreach (var flag in ev.ForbiddenFlags)
                if (state.HasFlag(flag)) return false;
            foreach (var cond in ev.ParameterConditions)
                if (!cond.Matches(state)) return false;

            if (ev.IntervalDays > 0)
            {
                var members = new HashSet<string>(
                    table.Events.Where(e => e.GroupKey == ev.GroupKey).Select(e => e.ScenarioId), StringComparer.Ordinal);
                var last = state.GetLastFinishedDate(members.Contains);
                if (last.HasValue && (date - last.Value.Date).TotalDays < ev.IntervalDays) return false;
            }
            return true;
        }

        /// <summary>
        /// 日付とタイミングから決まる乱数.
        /// 同じ日にセーブとロードをやり直しても、くじの結果が変わらないようにする.
        /// </summary>
        public static Random RandomFor(DateTime date, EventTiming timing)
        {
            int seed = date.Year * 10000 + date.Month * 100 + date.Day;
            return new Random(seed * 31 + (int)timing);
        }
    }
}
