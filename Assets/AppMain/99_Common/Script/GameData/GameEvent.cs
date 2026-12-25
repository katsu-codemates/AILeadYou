using System;
using System.Collections.Generic;
using System.Globalization;

namespace AILeadYou.GameData
{
    /// <summary>イベントが起きるタイミング.</summary>
    public enum EventTiming
    {
        /// <summary>その日になったとき.</summary>
        Day,
        /// <summary>学校のある日(土日祝以外)の放課後(一緒に帰るなど). 平日の行動のあとに選ぶ.</summary>
        AfterSchool,
        /// <summary>外出先(場所を選んでパラメータが上がったあとに選ぶ). 「場所」列で場所をしぼれる.</summary>
        Outing,
        /// <summary>デートの日(予約した日). 「相手」列のヒロインとのデートで起きる.</summary>
        Date,
        /// <summary>スマホ依存度が高くて休日を無駄にした日(デートの約束がない日).</summary>
        Wasted,
        /// <summary>スマホ依存度が高くて、デートの約束をすっぽかした日. 「相手」列のヒロインとの約束で起きる.</summary>
        NoShow,
    }

    /// <summary>
    /// イベント表の1行. 1イベント = 1シナリオ(シナリオIDがイベントの名前).
    /// 空の列は「条件なし」.
    /// </summary>
    public class GameEvent
    {
        public string ScenarioId;
        public EventTiming Timing;

        /// <summary>起きてよい期間(月日. 年は見ない). null ならいつでも.</summary>
        public MonthDayRange Dates;
        /// <summary>曜日の条件. null ならいつでも.</summary>
        public DayCondition Days;
        /// <summary>起きてよい外出先(Outing だけ). 空ならどこでも.</summary>
        public List<PlaceId> Places = new List<PlaceId>();
        /// <summary>
        /// デートの相手(Date の行では必ず入る). 「話題」シートでは話題提供の相手(空なら誰とでも).
        /// </summary>
        public HeroineId? Heroine;
        /// <summary>話題(「話題」シートの行だけ. Entertainment / Incident / Politics / Technology).</summary>
        public ParameterId? Topic;
        /// <summary>「話題」シートの「終わったら」が End: 呼んだシナリオが終わったら、元のシナリオに戻らずに終える.</summary>
        public bool EndsAfter;

        public List<string> RequiredScenarios = new List<string>();
        public List<string> RequiredFlags = new List<string>();
        public List<string> ForbiddenFlags = new List<string>();
        public List<ParameterCondition> ParameterConditions = new List<ParameterCondition>();

        /// <summary>条件がそろった日に起きる確率(0〜100).</summary>
        public int Probability = 100;
        /// <summary>間隔を数えるまとまり. 空ならシナリオIDごと.</summary>
        public string Group = "";
        /// <summary>同じグループのイベントを最後に見てから空ける日数. 0なら空けない.</summary>
        public int IntervalDays;
        /// <summary>見られる回数の上限. 0なら何度でも.</summary>
        public int MaxCount;
        /// <summary>同じ日・同じタイミングで複数そろったときに大きいものから選ぶ.</summary>
        public int Priority;

        /// <summary>Excelの行番号(同じ優先度なら上の行を先にする. エラー表示にも使う).</summary>
        public int Row;

        /// <summary>間隔を数えるときのグループ名.</summary>
        public string GroupKey => string.IsNullOrEmpty(Group) ? ScenarioId : Group;
    }

    /// <summary>月日の期間(年は見ない). 12/20-1/10 のように年をまたいでもよい.</summary>
    public class MonthDayRange
    {
        public int StartMonth, StartDay, EndMonth, EndDay;

        public bool Contains(DateTime date)
        {
            int d = date.Month * 100 + date.Day;
            int s = StartMonth * 100 + StartDay;
            int e = EndMonth * 100 + EndDay;
            return s <= e ? (s <= d && d <= e) : (d >= s || d <= e);
        }

        public override string ToString()
        {
            string start = $"{StartMonth}/{StartDay}";
            return StartMonth == EndMonth && StartDay == EndDay ? start : $"{start}-{EndMonth}/{EndDay}";
        }
    }

    /// <summary>曜日の条件. 書いたもののどれか1つに合えばよい.</summary>
    public class DayCondition
    {
        public readonly HashSet<DayOfWeek> DaysOfWeek = new HashSet<DayOfWeek>();
        /// <summary>平日(土日祝以外).</summary>
        public bool Weekday;
        /// <summary>土日祝.</summary>
        public bool Holiday;
        /// <summary>祝日だけ(土日は含まない. 振替休日は含む).</summary>
        public bool PublicHoliday;
        /// <summary>書かれた順の文字(書き出し用).</summary>
        public readonly List<string> Tokens = new List<string>();

        /// <param name="isHoliday">土日祝か</param>
        /// <param name="isPublicHoliday">祝日(振替休日を含む)か</param>
        public bool Matches(DateTime date, bool isHoliday, bool isPublicHoliday = false)
        {
            if (DaysOfWeek.Contains(date.DayOfWeek)) return true;
            if (Weekday && !isHoliday) return true;
            if (Holiday && isHoliday) return true;
            if (PublicHoliday && isPublicHoliday) return true;
            return false;
        }

        public override string ToString() => string.Join(",", Tokens);
    }

    /// <summary>パラメータの条件(例 Kindness&gt;=40).</summary>
    public class ParameterCondition
    {
        public ParameterId Parameter;
        public string Operator;
        public float Value;

        public bool Matches(GameState state)
        {
            float v = state.GetParameter(Parameter);
            switch (Operator)
            {
                case ">=": return v >= Value;
                case "<=": return v <= Value;
                case ">": return v > Value;
                case "<": return v < Value;
                case "==": return Math.Abs(v - Value) < 0.0001f;
                default: return false;
            }
        }

        public override string ToString()
        {
            return $"{Parameter}{Operator}{Value.ToString(CultureInfo.InvariantCulture)}";
        }
    }

    /// <summary>
    /// イベントを選ぶときの「いつ・どこで」.
    /// </summary>
    public class EventContext
    {
        public DateTime Date;
        /// <summary>土日祝か.</summary>
        public bool IsHoliday;
        /// <summary>祝日(振替休日を含む)か.</summary>
        public bool IsPublicHoliday;
        /// <summary>外出先(Outing のとき).</summary>
        public PlaceId? Place;
        /// <summary>デートの相手(Date のとき).</summary>
        public HeroineId? Heroine;
    }
}
