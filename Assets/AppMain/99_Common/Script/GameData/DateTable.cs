using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using AILeadYou.Csv;

namespace AILeadYou.GameData
{
    /// <summary>デートの会話の種類.</summary>
    public enum DateTalkKind
    {
        /// <summary>誘い文(自分の吹き出し).</summary>
        Invite,
        /// <summary>OKの返事.</summary>
        Accept,
        /// <summary>断りの返事.</summary>
        Decline,
    }

    /// <summary>ヒロインごとのデートの設定(「デート」シートの1行).</summary>
    public class DateSetting
    {
        public HeroineId Heroine;
        /// <summary>立っていたらデートに誘える.</summary>
        public string UnlockFlag;
        /// <summary>基本の成功率(%).</summary>
        public float BaseRate;
        /// <summary>好感度1あたりに足す成功率(%).</summary>
        public float LovePointRate;
        /// <summary>成功したときのストレスの増減.</summary>
        public float SuccessStress;
        /// <summary>断られたときのストレスの増減.</summary>
        public float FailureStress;
        public int Row;
    }

    /// <summary>デートの会話の1文(「デートの会話」シートの1行).</summary>
    public class DateTalk
    {
        public HeroineId Heroine;
        public DateTalkKind Kind;
        public string Text;
        public List<ScenarioCondition> Conditions = new List<ScenarioCondition>();
        public int Row;
    }

    /// <summary>
    /// デートの表. ゲームデータ.xlsx の2つのシートから作る.
    /// ・「デート」シート → Resources/GameData/Dates.csv (ヒロインごとの解禁フラグと数字)
    /// ・「デートの会話」シート → Resources/GameData/DateTalks.csv (誘い文・返事. 何通りでも書ける)
    /// どちらも1行目の見出しの名前で列を探す. 「メモ」列と見出しが # で始まる列は読まない.
    /// </summary>
    public class DateTable
    {
        // 「デート」シートの見出し.
        public const string ColHeroine = "ヒロイン";
        public const string ColUnlockFlag = "解禁フラグ";
        public const string ColBaseRate = "基本成功率";
        public const string ColLovePointRate = "好感度係数";
        public const string ColSuccessStress = "成功時ストレス";
        public const string ColFailureStress = "失敗時ストレス";
        // 「デートの会話」シートの見出し.
        public const string ColKind = "種類";
        public const string ColText = "文";
        public const string ColConditions = "条件";
        public const string ColMemo = "メモ";

        static readonly string[] SettingColumns = { ColHeroine, ColUnlockFlag, ColBaseRate, ColLovePointRate, ColSuccessStress, ColFailureStress };
        static readonly string[] TalkColumns = { ColHeroine, ColKind, ColText, ColConditions };

        readonly List<DateSetting> settings = new List<DateSetting>();
        readonly List<DateTalk> talks = new List<DateTalk>();

        public IReadOnlyList<DateSetting> Settings => settings;
        public IReadOnlyList<DateTalk> Talks => talks;

        public DateSetting Find(HeroineId heroine) => settings.FirstOrDefault(s => s.Heroine == heroine);

        /// <summary>
        /// 2つのシートから表を作る. 問題は errors に「シート名 n行目: …」の形で足す.
        /// knownScenarioIds / flagList を渡すと、条件のシナリオIDやフラグ名がそこにあるかも確かめる.
        /// </summary>
        public static DateTable Parse(IList<string[]> settingRows, IList<string[]> talkRows, List<string> errors,
            ICollection<string> knownScenarioIds = null, FlagList flagList = null, string settingSheet = "デート", string talkSheet = "デートの会話")
        {
            var table = new DateTable();
            table.ParseSettings(settingRows, e => errors?.Add($"「{settingSheet}」{e}"), flagList);
            table.ParseTalks(talkRows, e => errors?.Add($"「{talkSheet}」{e}"), knownScenarioIds, flagList);

            // 誘えるヒロインには、誘い文・OK・断りが少なくとも1つずつ要る.
            foreach (var s in table.settings)
            {
                foreach (DateTalkKind kind in Enum.GetValues(typeof(DateTalkKind)))
                {
                    if (!table.talks.Any(t => t.Heroine == s.Heroine && t.Kind == kind))
                        errors?.Add($"「{talkSheet}」 {s.Heroine} の {kind} が1つもありません");
                }
            }
            return table;
        }

        void ParseSettings(IList<string[]> rows, Action<string> error, FlagList flagList)
        {
            var columns = ReadHeader(rows, SettingColumns, error);
            if (columns == null) return;

            for (int i = 1; i < rows.Count; i++)
            {
                var row = rows[i];
                if (CsvParser.IsEmptyRow(row)) continue;
                int line = i + 1;
                string Cell(string col) => columns.TryGetValue(col, out int idx) && idx < row.Length && row[idx] != null ? row[idx].Trim() : "";
                if (SettingColumns.All(c => Cell(c).Length == 0)) continue;

                var rowErrors = new List<string>();
                var s = new DateSetting { Row = line };

                if (!HeroineIds.TryParse(Cell(ColHeroine), out s.Heroine))
                    rowErrors.Add($"{ColHeroine}「{Cell(ColHeroine)}」はいません(使える名前: {HeroineIds.NameList})");
                else if (settings.Any(x => x.Heroine == s.Heroine))
                    rowErrors.Add($"{s.Heroine} の行が2つあります");

                s.UnlockFlag = Cell(ColUnlockFlag);
                var flagError = FlagName.GetError(s.UnlockFlag);
                if (flagError != null) rowErrors.Add($"{ColUnlockFlag}: {flagError}");
                else if (flagList != null && !flagList.Contains(s.UnlockFlag)) rowErrors.Add($"{ColUnlockFlag}: フラグ「{s.UnlockFlag}」はフラグ一覧にありません");

                s.BaseRate = ParseNumber(Cell(ColBaseRate), ColBaseRate, rowErrors);
                s.LovePointRate = ParseNumber(Cell(ColLovePointRate), ColLovePointRate, rowErrors);
                s.SuccessStress = ParseNumber(Cell(ColSuccessStress), ColSuccessStress, rowErrors);
                s.FailureStress = ParseNumber(Cell(ColFailureStress), ColFailureStress, rowErrors);

                if (rowErrors.Count > 0)
                {
                    foreach (var e in rowErrors) error($" {line}行目: {e}");
                    continue;
                }
                settings.Add(s);
            }
        }

        void ParseTalks(IList<string[]> rows, Action<string> error, ICollection<string> knownScenarioIds, FlagList flagList)
        {
            var columns = ReadHeader(rows, TalkColumns, error);
            if (columns == null) return;

            for (int i = 1; i < rows.Count; i++)
            {
                var row = rows[i];
                if (CsvParser.IsEmptyRow(row)) continue;
                int line = i + 1;
                string Cell(string col) => columns.TryGetValue(col, out int idx) && idx < row.Length && row[idx] != null ? row[idx].Trim() : "";
                if (TalkColumns.All(c => Cell(c).Length == 0)) continue;

                var rowErrors = new List<string>();
                var t = new DateTalk { Row = line };

                if (!HeroineIds.TryParse(Cell(ColHeroine), out t.Heroine))
                    rowErrors.Add($"{ColHeroine}「{Cell(ColHeroine)}」はいません(使える名前: {HeroineIds.NameList})");
                if (!Enum.GetNames(typeof(DateTalkKind)).Contains(Cell(ColKind)))
                    rowErrors.Add($"{ColKind}「{Cell(ColKind)}」は使えません(使えるもの: {string.Join(", ", Enum.GetNames(typeof(DateTalkKind)))})");
                else t.Kind = (DateTalkKind)Enum.Parse(typeof(DateTalkKind), Cell(ColKind));

                // 文は前後の空白も含めてそのまま使う(改行も書ける).
                t.Text = columns.TryGetValue(ColText, out int textIdx) && textIdx < row.Length && row[textIdx] != null ? row[textIdx] : "";
                if (t.Text.Trim().Length == 0) rowErrors.Add($"{ColText}が空です");

                t.Conditions = ScenarioCondition.ParseList(Cell(ColConditions), e => rowErrors.Add($"{ColConditions}: {e}"), knownScenarioIds, flagList);

                if (rowErrors.Count > 0)
                {
                    foreach (var e in rowErrors) error($" {line}行目: {e}");
                    continue;
                }
                talks.Add(t);
            }
        }

        static Dictionary<string, int> ReadHeader(IList<string[]> rows, string[] known, Action<string> error)
        {
            if (rows == null || rows.Count == 0)
            {
                error(" 見出しの行がありません");
                return null;
            }
            var columns = new Dictionary<string, int>();
            var header = rows[0];
            for (int c = 0; c < header.Length; c++)
            {
                string name = (header[c] ?? "").Trim();
                if (name.Length == 0 || name.StartsWith("#") || name == ColMemo) continue;
                if (!known.Contains(name))
                {
                    error($" 1行目: 「{name}」という列は使えません(使える列: {string.Join(", ", known)}, {ColMemo})");
                    continue;
                }
                if (columns.ContainsKey(name))
                {
                    error($" 1行目: 「{name}」の列が2つあります");
                    continue;
                }
                columns[name] = c;
            }
            bool ok = true;
            foreach (var col in known)
            {
                if (columns.ContainsKey(col)) continue;
                // 条件列は省略してよい.
                if (col == ColConditions) continue;
                error($" 1行目: 「{col}」の列がありません");
                ok = false;
            }
            return ok ? columns : null;
        }

        static float ParseNumber(string text, string column, List<string> errors)
        {
            if (string.IsNullOrEmpty(text)) return 0f;
            if (float.TryParse(text.TrimEnd('%', '％'), NumberStyles.Float, CultureInfo.InvariantCulture, out float v)) return v;
            errors.Add($"{column}「{text}」は数で書いてください");
            return 0f;
        }

        /// <summary>「デート」シートを書き出す行(見出しつき).</summary>
        /// <summary>
        /// 誘えるヒロインそれぞれに、デートの日のイベント(タイミング Date)と、
        /// すっぽかした日のイベント(タイミング NoShow)が1行以上あるかを確かめる(書き出しで使う).
        /// </summary>
        public static void CheckEventCoverage(DateTable dates, EventTable events, List<string> errors)
        {
            foreach (var s in dates.Settings)
            {
                if (!events.Events.Any(ev => ev.Timing == EventTiming.Date && ev.Heroine == s.Heroine))
                    errors.Add($"{s.Heroine} とのデートのイベント(タイミング Date, 相手 {s.Heroine})が1行もありません");
                if (!events.Events.Any(ev => ev.Timing == EventTiming.NoShow && ev.Heroine == s.Heroine))
                    errors.Add($"{s.Heroine} とのデートをすっぽかしたときのイベント(タイミング NoShow, 相手 {s.Heroine})が1行もありません");
            }
        }

        public List<string[]> SettingsToRows()
        {
            var rows = new List<string[]> { SettingColumns.ToArray() };
            foreach (var s in settings)
            {
                rows.Add(new[]
                {
                    s.Heroine.ToString(), s.UnlockFlag, Format(s.BaseRate), Format(s.LovePointRate),
                    Format(s.SuccessStress), Format(s.FailureStress),
                });
            }
            return rows;
        }

        /// <summary>「デートの会話」シートを書き出す行(見出しつき).</summary>
        public List<string[]> TalksToRows()
        {
            var rows = new List<string[]> { TalkColumns.ToArray() };
            foreach (var t in talks)
            {
                rows.Add(new[] { t.Heroine.ToString(), t.Kind.ToString(), t.Text, string.Join(",", t.Conditions) });
            }
            return rows;
        }

        static string Format(float v) => v.ToString(CultureInfo.InvariantCulture);
    }
}
