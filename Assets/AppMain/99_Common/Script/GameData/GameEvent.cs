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
        /// <summary>平日の放課後(一緒に帰るなど).</summary>
        AfterSchool,
        /// <summary>外出先.</summary>
        Outing,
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
        /// <summary>書かれた順の文字(書き出し用).</summary>
        public readonly List<string> Tokens = new List<string>();

        public bool Matches(DateTime date, bool isHoliday)
        {
            if (DaysOfWeek.Contains(date.DayOfWeek)) return true;
            if (Weekday && !isHoliday) return true;
            if (Holiday && isHoliday) return true;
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
}
