using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;
using AILeadYou.Csv;

namespace AILeadYou.GameData
{
    /// <summary>
    /// イベント表(ゲームデータ.xlsx の「イベント」シート → Resources/GameData/Events.csv).
    /// 1行目の見出しの名前で列を探すので、列の順番を入れ替えたり、あとから列を足したりしてもよい.
    /// 「メモ」列と、見出しが # で始まる列は読まない.
    /// </summary>
    public class EventTable
    {
        // 見出しの名前.
        public const string ColScenarioId = "シナリオID";
        public const string ColTiming = "タイミング";
        public const string ColDate = "日付";
        public const string ColDays = "曜日";
        public const string ColPlaces = "場所";
        public const string ColHeroine = "相手";
        public const string ColRequiredScenarios = "必要な終了済み";
        public const string ColRequiredFlags = "必要なフラグ";
        public const string ColForbiddenFlags = "立っていてはいけないフラグ";
        public const string ColParameters = "パラメータ条件";
        public const string ColProbability = "確率";
        public const string ColGroup = "グループ";
        public const string ColInterval = "間隔";
        public const string ColMaxCount = "回数";
        public const string ColPriority = "優先度";
        public const string ColMemo = "メモ";
        // 「話題」シートだけの見出し.
        public const string ColTopic = "話題";
        public const string ColAfter = "終わったら";

        /// <summary>書き出すときの列の順番.</summary>
        static readonly string[] OutputColumns =
        {
            ColScenarioId, ColTiming, ColHeroine, ColDate, ColDays, ColPlaces, ColRequiredScenarios, ColRequiredFlags, ColForbiddenFlags,
            ColParameters, ColProbability, ColGroup, ColInterval, ColMaxCount, ColPriority,
        };

        /// <summary>「話題」シートの列の順番(タイミングと場所はない).</summary>
        static readonly string[] TopicColumns =
        {
            ColScenarioId, ColTopic, ColHeroine, ColDate, ColDays, ColRequiredScenarios, ColRequiredFlags, ColForbiddenFlags,
            ColParameters, ColProbability, ColGroup, ColInterval, ColMaxCount, ColPriority, ColAfter,
        };

        /// <summary>「話題」シートから作った表か.</summary>
        public bool IsTopicTable { get; private set; }

        string[] Columns => IsTopicTable ? TopicColumns : OutputColumns;

        static readonly Regex ParameterPattern = new Regex(@"^([A-Za-z][A-Za-z0-9]*)\s*(>=|<=|==|>|<)\s*(-?[0-9]+(?:\.[0-9]+)?)$");
        static readonly Regex MonthDayPattern = new Regex(@"^([0-9]{1,2})/([0-9]{1,2})$");

        readonly List<GameEvent> events = new List<GameEvent>();

        /// <summary>表の順番どおりのイベント.</summary>
        public IReadOnlyList<GameEvent> Events => events;

        public GameEvent Find(string scenarioId)
        {
            return events.FirstOrDefault(e => e.ScenarioId == scenarioId);
        }

        /// <summary>
        /// シートやCSVの行から表を作る. 問題は errors に「n行目: …」の形で足し、その行は表に入れない.
        /// </summary>
        /// <param name="knownScenarioIds">あるシナリオIDの一覧(null なら確かめない)</param>
        /// <param name="flagList">使ってよいフラグの一覧(null なら名前の決まりだけ確かめる)</param>
        public static EventTable Parse(IList<string[]> rows, List<string> errors,
                                       ICollection<string> knownScenarioIds = null, FlagList flagList = null)
        {
            return ParseCore(rows, errors, knownScenarioIds, flagList, false);
        }

        /// <summary>
        /// 「話題」シート(ゲームデータ.xlsx → Resources/GameData/Topics.csv)を読む.
        /// 列はイベント表とほぼ同じで、タイミング・場所の代わりに「話題」(必須)と「終わったら」(Return / End)がある.
        /// 「相手」は空なら誰とでも.
        /// </summary>
        public static EventTable ParseTopics(IList<string[]> rows, List<string> errors,
                                             ICollection<string> knownScenarioIds = null, FlagList flagList = null)
        {
            return ParseCore(rows, errors, knownScenarioIds, flagList, true);
        }

        static EventTable ParseCore(IList<string[]> rows, List<string> errors,
                                    ICollection<string> knownScenarioIds, FlagList flagList, bool topicMode)
        {
            var table = new EventTable { IsTopicTable = topicMode };
            var outputColumns = table.Columns;
            if (rows == null || rows.Count == 0)
            {
                errors?.Add("見出しの行がありません");
                return table;
            }

            // 見出しから列の場所を引く.
            var columns = new Dictionary<string, int>();
            var header = rows[0];
            var known = new HashSet<string>(outputColumns) { ColMemo };
            for (int c = 0; c < header.Length; c++)
            {
                string name = (header[c] ?? "").Trim();
                if (name.Length == 0 || name.StartsWith("#")) continue;
                if (!known.Contains(name))
                {
                    errors?.Add($"1行目: 「{name}」という列は使えません(使える列: {string.Join(", ", outputColumns)}, {ColMemo})");
                    continue;
                }
                if (columns.ContainsKey(name))
                {
                    errors?.Add($"1行目: 「{name}」の列が2つあります");
                    continue;
                }
                columns[name] = c;
            }
            foreach (var required in new[] { ColScenarioId, topicMode ? ColTopic : ColTiming })
            {
                if (!columns.ContainsKey(required))
                {
                    errors?.Add($"1行目: 「{required}」の列がありません");
                    return table;
                }
            }

            var seen = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 1; i < rows.Count; i++)
            {
                var row = rows[i];
                if (CsvParser.IsEmptyRow(row)) continue;

                int line = i + 1;
                var rowErrors = new List<string>();
                string Cell(string col) => columns.TryGetValue(col, out int idx) && idx < row.Length && row[idx] != null ? row[idx].Trim() : "";

                var ev = new GameEvent { Row = line };

                // メモだけの行は飛ばす.
                bool onlyMemo = outputColumns.All(col => Cell(col).Length == 0);
                if (onlyMemo) continue;

                ev.ScenarioId = Cell(ColScenarioId);
                var idError = ScenarioId.GetError(ev.ScenarioId);
                if (idError != null) rowErrors.Add(idError);
                else if (!seen.Add(ev.ScenarioId)) rowErrors.Add($"シナリオID「{ev.ScenarioId}」の行が2つあります(1シナリオにつき1行)");
                else if (knownScenarioIds != null && !knownScenarioIds.Contains(ev.ScenarioId))
                    rowErrors.Add($"シナリオ「{ev.ScenarioId}」がありません(シナリオのブックにそのシートがあるか確認してください)");

                string timing = Cell(ColTiming);
                if (topicMode)
                {
                    string topicName = Cell(ColTopic);
                    if (ParameterIds.TryParse(topicName, out var topic) && ParameterIds.IsTopic(topic)) ev.Topic = topic;
                    else rowErrors.Add($"{ColTopic}「{topicName}」はありません(使える話題: {ScenarioScript.TopicNames})");

                    string after = Cell(ColAfter);
                    if (after == "End") ev.EndsAfter = true;
                    else if (after.Length > 0 && after != "Return") rowErrors.Add($"{ColAfter}「{after}」は使えません(Return か End。空なら Return)");
                }
                else if (Enum.GetNames(typeof(EventTiming)).Contains(timing)) ev.Timing = (EventTiming)Enum.Parse(typeof(EventTiming), timing);
                else rowErrors.Add($"タイミング「{timing}」は使えません(使えるもの: {string.Join(", ", Enum.GetNames(typeof(EventTiming)))})");

                ev.Dates = ParseDates(Cell(ColDate), rowErrors);
                ev.Days = ParseDays(Cell(ColDays), rowErrors);

                foreach (var name in SplitList(Cell(ColPlaces)))
                {
                    if (PlaceIds.TryParse(name, out var place)) ev.Places.Add(place);
                    else rowErrors.Add($"{ColPlaces}「{name}」はありません(使える場所: {PlaceIds.NameList})");
                }
                if (ev.Places.Count > 0 && timing != nameof(EventTiming.Outing))
                    rowErrors.Add($"{ColPlaces}はタイミングが Outing の行にだけ書けます");

                string heroine = Cell(ColHeroine);
                if (heroine.Length > 0)
                {
                    if (HeroineIds.TryParse(heroine, out var h)) ev.Heroine = h;
                    else rowErrors.Add($"{ColHeroine}「{heroine}」はいません(使える名前: {HeroineIds.NameList})");
                    if (!topicMode && !NeedsHeroine(timing)) rowErrors.Add($"{ColHeroine}はタイミングが Date / NoShow の行にだけ書けます");
                }
                else if (!topicMode && NeedsHeroine(timing))
                {
                    rowErrors.Add($"タイミングが {timing} の行には{ColHeroine}を書いてください(使える名前: {HeroineIds.NameList})");
                }

                foreach (var id in SplitList(Cell(ColRequiredScenarios)))
                {
                    var e = ScenarioId.GetError(id);
                    if (e != null) rowErrors.Add($"{ColRequiredScenarios}: {e}");
                    else if (knownScenarioIds != null && !knownScenarioIds.Contains(id)) rowErrors.Add($"{ColRequiredScenarios}: シナリオ「{id}」がありません");
                    else ev.RequiredScenarios.Add(id);
                }

                ParseFlags(Cell(ColRequiredFlags), ColRequiredFlags, ev.RequiredFlags, flagList, rowErrors);
                ParseFlags(Cell(ColForbiddenFlags), ColForbiddenFlags, ev.ForbiddenFlags, flagList, rowErrors);

                foreach (var item in SplitList(Cell(ColParameters)))
                {
                    var m = ParameterPattern.Match(item);
                    if (!m.Success)
                    {
                        rowErrors.Add($"{ColParameters}「{item}」は「名前 比べ方 数」の形になっていません(例 Kindness>=40)");
                        continue;
                    }
                    if (!ParameterIds.TryParse(m.Groups[1].Value, out var id))
                    {
                        rowErrors.Add($"{ColParameters}: パラメータ「{m.Groups[1].Value}」はありません(使える名前: {ParameterIds.NameList})");
                        continue;
                    }
                    ev.ParameterConditions.Add(new ParameterCondition
                    {
                        Parameter = id,
                        Operator = m.Groups[2].Value,
                        Value = float.Parse(m.Groups[3].Value, CultureInfo.InvariantCulture),
                    });
                }

                ev.Probability = ParseProbability(Cell(ColProbability), rowErrors);

                ev.Group = Cell(ColGroup);
                if (ev.Group.Length > 0 && !Regex.IsMatch(ev.Group, @"^[A-Za-z][A-Za-z0-9_]*$"))
                    rowErrors.Add($"{ColGroup}「{ev.Group}」は半角英数字と _ で書いてください");

                ev.IntervalDays = ParseInt(Cell(ColInterval), ColInterval, 0, rowErrors);
                ev.MaxCount = ParseInt(Cell(ColMaxCount), ColMaxCount, 0, rowErrors);
                ev.Priority = ParseInt(Cell(ColPriority), ColPriority, int.MinValue, rowErrors);

                if (rowErrors.Count > 0)
                {
                    foreach (var e in rowErrors) errors?.Add($"{line}行目: {e}");
                    continue;
                }
                table.events.Add(ev);
            }
            return table;
        }

        /// <summary>CSVに書き出す行(見出しつき. 日付などは決まった書き方にそろえる).</summary>
        public List<string[]> ToRows()
        {
            var rows = new List<string[]> { Columns.ToArray() };
            foreach (var ev in events)
            {
                if (IsTopicTable)
                {
                    rows.Add(new[]
                    {
                        ev.ScenarioId,
                        ev.Topic?.ToString() ?? "",
                        ev.Heroine?.ToString() ?? "",
                        ev.Dates?.ToString() ?? "",
                        ev.Days?.ToString() ?? "",
                        string.Join(",", ev.RequiredScenarios),
                        string.Join(",", ev.RequiredFlags),
                        string.Join(",", ev.ForbiddenFlags),
                        string.Join(",", ev.ParameterConditions),
                        ev.Probability == 100 ? "" : ev.Probability.ToString(CultureInfo.InvariantCulture),
                        ev.Group,
                        ev.IntervalDays == 0 ? "" : ev.IntervalDays.ToString(CultureInfo.InvariantCulture),
                        ev.MaxCount == 0 ? "" : ev.MaxCount.ToString(CultureInfo.InvariantCulture),
                        ev.Priority == 0 ? "" : ev.Priority.ToString(CultureInfo.InvariantCulture),
                        ev.EndsAfter ? "End" : "",
                    });
                    continue;
                }
                rows.Add(new[]
                {
                    ev.ScenarioId,
                    ev.Timing.ToString(),
                    ev.Heroine?.ToString() ?? "",
                    ev.Dates?.ToString() ?? "",
                    ev.Days?.ToString() ?? "",
                    string.Join(",", ev.Places),
                    string.Join(",", ev.RequiredScenarios),
                    string.Join(",", ev.RequiredFlags),
                    string.Join(",", ev.ForbiddenFlags),
                    string.Join(",", ev.ParameterConditions),
                    ev.Probability == 100 ? "" : ev.Probability.ToString(CultureInfo.InvariantCulture),
                    ev.Group,
                    ev.IntervalDays == 0 ? "" : ev.IntervalDays.ToString(CultureInfo.InvariantCulture),
                    ev.MaxCount == 0 ? "" : ev.MaxCount.ToString(CultureInfo.InvariantCulture),
                    ev.Priority == 0 ? "" : ev.Priority.ToString(CultureInfo.InvariantCulture),
                });
            }
            return rows;
        }

        /// <summary>「相手」列が必要なタイミング(デートの日・すっぽかした日).</summary>
        static bool NeedsHeroine(string timing) => timing == nameof(EventTiming.Date) || timing == nameof(EventTiming.NoShow);

        // ------------------------------------------------------------------
        // 値の読み方
        // ------------------------------------------------------------------

        /// <summary>半角の , で区切る(全角の 、 , も許す).</summary>
        internal static IEnumerable<string> SplitList(string text)
        {
            if (string.IsNullOrEmpty(text)) yield break;
            foreach (var part in text.Split(',', '、', '，', '\n'))
            {
                var t = part.Trim();
                if (t.Length > 0) yield return t;
            }
        }

        static MonthDayRange ParseDates(string text, List<string> errors)
        {
            if (string.IsNullOrEmpty(text)) return null;

            // Excelが「4/8」を日付に変えると、シリアル値(数)で入ってくる.
            if (double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out double serial))
            {
                if (serial >= 1 && serial < 2958466)
                {
                    var d = DateTime.FromOADate(serial);
                    return new MonthDayRange { StartMonth = d.Month, StartDay = d.Day, EndMonth = d.Month, EndDay = d.Day };
                }
                errors.Add($"{ColDate}「{text}」を読めません(例 4/8, 4/19-4/30)");
                return null;
            }

            var parts = text.Replace('～', '-').Replace('〜', '-').Replace('~', '-').Split('-');
            if (parts.Length > 2 || !TryParseMonthDay(parts[0].Trim(), out int sm, out int sd)
                || (parts.Length == 2 && !TryParseMonthDay(parts[1].Trim(), out _, out _)))
            {
                errors.Add($"{ColDate}「{text}」を読めません(例 4/8, 4/19-4/30)");
                return null;
            }
            int em = sm, ed = sd;
            if (parts.Length == 2) TryParseMonthDay(parts[1].Trim(), out em, out ed);
            return new MonthDayRange { StartMonth = sm, StartDay = sd, EndMonth = em, EndDay = ed };
        }

        static bool TryParseMonthDay(string text, out int month, out int day)
        {
            month = day = 0;
            var m = MonthDayPattern.Match(text);
            if (!m.Success) return false;
            month = int.Parse(m.Groups[1].Value, CultureInfo.InvariantCulture);
            day = int.Parse(m.Groups[2].Value, CultureInfo.InvariantCulture);
            // うるう年でも確かめられるよう2024年で見る.
            return month >= 1 && month <= 12 && day >= 1 && day <= DateTime.DaysInMonth(2024, month);
        }

        static readonly Dictionary<string, DayOfWeek> DayNames = new Dictionary<string, DayOfWeek>(StringComparer.Ordinal)
        {
            { "Mon", DayOfWeek.Monday }, { "Tue", DayOfWeek.Tuesday }, { "Wed", DayOfWeek.Wednesday },
            { "Thu", DayOfWeek.Thursday }, { "Fri", DayOfWeek.Friday }, { "Sat", DayOfWeek.Saturday },
            { "Sun", DayOfWeek.Sunday },
        };

        static DayCondition ParseDays(string text, List<string> errors)
        {
            var items = SplitList(text).ToList();
            if (items.Count == 0) return null;

            var cond = new DayCondition();
            foreach (var item in items)
            {
                if (DayNames.TryGetValue(item, out var dow)) cond.DaysOfWeek.Add(dow);
                else if (item == "Weekday") cond.Weekday = true;
                else if (item == "Holiday") cond.Holiday = true;
                else if (item == "PublicHoliday") cond.PublicHoliday = true;
                else
                {
                    errors.Add($"{ColDays}「{item}」は使えません(使えるもの: Mon, Tue, Wed, Thu, Fri, Sat, Sun, Weekday, Holiday, PublicHoliday)");
                    continue;
                }
                cond.Tokens.Add(item);
            }
            return cond;
        }

        static void ParseFlags(string text, string column, List<string> into, FlagList flagList, List<string> errors)
        {
            foreach (var name in SplitList(text))
            {
                var e = FlagName.GetError(name);
                if (e != null) errors.Add($"{column}: {e}");
                else if (flagList != null && !flagList.Contains(name)) errors.Add($"{column}: フラグ「{name}」はフラグ一覧にありません");
                else into.Add(name);
            }
        }

        static int ParseProbability(string text, List<string> errors)
        {
            if (string.IsNullOrEmpty(text)) return 100;
            string t = text.TrimEnd('%', '％').Trim();
            if (!double.TryParse(t, NumberStyles.Float, CultureInfo.InvariantCulture, out double value))
            {
                errors.Add($"{ColProbability}「{text}」は0〜100の数で書いてください");
                return 100;
            }
            // セルの書式が「%」だと 15% が 0.15 で入ってくる.
            if (t == text && value > 0 && value < 1) value *= 100;
            int p = (int)Math.Round(value);
            if (p < 0 || p > 100)
            {
                errors.Add($"{ColProbability}「{text}」は0〜100の数で書いてください");
                return 100;
            }
            return p;
        }

        static int ParseInt(string text, string column, int min, List<string> errors)
        {
            if (string.IsNullOrEmpty(text)) return 0;
            if (int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out int value) && value >= min) return value;
            errors.Add(min == 0 ? $"{column}「{text}」は0以上の整数で書いてください" : $"{column}「{text}」は整数で書いてください");
            return 0;
        }
    }
}
