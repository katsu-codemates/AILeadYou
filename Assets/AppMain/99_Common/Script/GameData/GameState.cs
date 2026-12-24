using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace AILeadYou.GameData
{
    /// <summary>
    /// ゲームの進み具合をまとめたもの: 日付・パラメータ・フラグ・終わったシナリオ.
    /// イベントの発生条件はここを見て判定する. Unityに依存しないので、EditModeテストで確かめられる.
    /// ゲーム中の唯一の実体は GameSession.Current (シーンをまたいで残る).
    /// </summary>
    public class GameState
    {
        /// <summary>セーブデータの形の版.</summary>
        public const int SaveVersion = 1;

        /// <summary>ゲーム開始日.</summary>
        public static readonly DateTime StartDate = new DateTime(2025, 4, 5);

        const string DateFormat = "yyyy/MM/dd";

        // ----------------------------------------------------------------
        // 日付
        // ----------------------------------------------------------------

        DateTime currentDate = StartDate;

        /// <summary>今日の日付(時刻は持たない).</summary>
        public DateTime CurrentDate
        {
            get => currentDate;
            set => currentDate = value.Date;
        }

        /// <summary>最後にイベントを発生させた日付(同じ日に二度起こさないため).</summary>
        public DateTime? HandledEventDate { get; set; }

        /// <summary>
        /// その日の行動を終えた日付. 放課後や外出のイベントでシナリオへ行ったときに入れ、
        /// 育成画面に戻ったら(同じ日なら)次の日へ進む.
        /// </summary>
        public DateTime? DayDoneDate { get; set; }

        /// <summary>今日の行動はもう終わっているか.</summary>
        public bool IsTodayDone => DayDoneDate.HasValue && DayDoneDate.Value.Date == currentDate;

        // ----------------------------------------------------------------
        // デートの予約(1つだけ持てる)
        // ----------------------------------------------------------------

        /// <summary>予約しているデートの相手(なければ null).</summary>
        public HeroineId? DateHeroine { get; private set; }

        /// <summary>予約しているデートの日付(なければ null).</summary>
        public DateTime? DateReservedDate { get; private set; }

        public bool HasDateReservation => DateHeroine.HasValue && DateReservedDate.HasValue;

        public void ReserveDate(HeroineId heroine, DateTime date)
        {
            DateHeroine = heroine;
            DateReservedDate = date.Date;
        }

        public void ClearDateReservation()
        {
            DateHeroine = null;
            DateReservedDate = null;
        }

        // ----------------------------------------------------------------
        // パラメータ
        // ----------------------------------------------------------------

        readonly float[] parameters = new float[ParameterIds.All.Count];

        public GameState()
        {
            foreach (var id in ParameterIds.All)
            {
                if (ParameterIds.IsTopic(id)) parameters[(int)id] = ParameterIds.TopicMax / 4f;
            }
        }

        public float GetParameter(ParameterId id) => parameters[(int)id];

        /// <summary>
        /// 値をそのまま入れる(0〜上限に収める). 話題パラメータでも、ほかの3つは動かさない.
        /// セーブデータの読み込み用. ゲーム中に値を変えるときは ChangeParameter を使う.
        /// </summary>
        public void SetParameter(ParameterId id, float value)
        {
            if (float.IsNaN(value)) value = 0f;
            parameters[(int)id] = Math.Max(0f, Math.Min(ParameterIds.Max(id), value));
        }

        /// <summary>
        /// ゲーム中に値を変える(シナリオの Param など). 0〜上限に収める.
        /// 話題パラメータは、ほかの3つを今の比率のまま増減させて合計を100に保つ
        /// (ほかの3つがすべて0なら、残りを3等分する).
        /// </summary>
        public void ChangeParameter(ParameterId id, float value)
        {
            SetParameter(id, value);
            if (!ParameterIds.IsTopic(id)) return;

            float rest = ParameterIds.TopicMax - parameters[(int)id];
            var others = ParameterIds.All.Where(p => ParameterIds.IsTopic(p) && p != id).ToList();
            float otherTotal = others.Sum(p => parameters[(int)p]);
            foreach (var p in others)
            {
                parameters[(int)p] = otherTotal > 0.0001f
                    ? parameters[(int)p] * rest / otherTotal
                    : rest / others.Count;
            }
        }

        // ----------------------------------------------------------------
        // フラグ(名前つきのオン/オフ. 立っているものだけを持つ)
        // ----------------------------------------------------------------

        readonly HashSet<string> flags = new HashSet<string>(StringComparer.Ordinal);

        public bool HasFlag(string name) => name != null && flags.Contains(name);

        /// <summary>フラグを立てる(on = false で下ろす). 名前が決まりに合わなければ何もせず false.</summary>
        public bool SetFlag(string name, bool on = true)
        {
            if (!FlagName.IsValid(name)) return false;
            if (on) flags.Add(name);
            else flags.Remove(name);
            return true;
        }

        /// <summary>立っているフラグ(名前順).</summary>
        public IEnumerable<string> Flags => flags.OrderBy(f => f, StringComparer.Ordinal);

        // ----------------------------------------------------------------
        // 終わったシナリオ
        // ----------------------------------------------------------------

        class Record
        {
            public int Count;
            public DateTime LastDate;
        }

        readonly Dictionary<string, Record> finishedScenarios = new Dictionary<string, Record>(StringComparer.Ordinal);

        /// <summary>シナリオを最後まで見たことを記録する(日付は今日).</summary>
        public void MarkScenarioFinished(string scenarioId)
        {
            if (string.IsNullOrEmpty(scenarioId)) return;
            if (!finishedScenarios.TryGetValue(scenarioId, out var record))
            {
                record = new Record();
                finishedScenarios[scenarioId] = record;
            }
            record.Count++;
            record.LastDate = currentDate;
        }

        public bool IsScenarioFinished(string scenarioId)
        {
            return scenarioId != null && finishedScenarios.ContainsKey(scenarioId);
        }

        /// <summary>最後まで見た回数(見ていなければ0).</summary>
        public int GetScenarioFinishCount(string scenarioId)
        {
            return scenarioId != null && finishedScenarios.TryGetValue(scenarioId, out var r) ? r.Count : 0;
        }

        /// <summary>最後に見終わった日付(見ていなければ null).</summary>
        public DateTime? GetScenarioLastFinishedDate(string scenarioId)
        {
            return scenarioId != null && finishedScenarios.TryGetValue(scenarioId, out var r) ? r.LastDate : (DateTime?)null;
        }

        /// <summary>
        /// 条件に合うシナリオのうち、最後に見終わった日付(なければ null).
        /// 「一緒に帰るイベントは週1回まで」のように、種類ごとの間隔を見るときに使う.
        /// </summary>
        public DateTime? GetLastFinishedDate(Func<string, bool> scenarioIdFilter)
        {
            DateTime? latest = null;
            foreach (var kv in finishedScenarios)
            {
                if (scenarioIdFilter != null && !scenarioIdFilter(kv.Key)) continue;
                if (latest == null || kv.Value.LastDate > latest.Value) latest = kv.Value.LastDate;
            }
            return latest;
        }

        // ----------------------------------------------------------------
        // 話題提供で最後に呼んだシナリオ(相手と話題ごと. 同じ話が続かないようにする)
        // ----------------------------------------------------------------

        readonly Dictionary<string, string> lastTopicScenarios = new Dictionary<string, string>(StringComparer.Ordinal);

        static string TopicKey(HeroineId? heroine, ParameterId topic) => $"{(heroine.HasValue ? heroine.Value.ToString() : "")}|{topic}";

        /// <summary>その相手・話題で最後に呼んだシナリオ(なければ null).</summary>
        public string GetLastTopicScenario(HeroineId? heroine, ParameterId topic)
        {
            return lastTopicScenarios.TryGetValue(TopicKey(heroine, topic), out var id) ? id : null;
        }

        public void SetLastTopicScenario(HeroineId? heroine, ParameterId topic, string scenarioId)
        {
            if (string.IsNullOrEmpty(scenarioId)) return;
            lastTopicScenarios[TopicKey(heroine, topic)] = scenarioId;
        }

        // ----------------------------------------------------------------
        // セーブデータとの変換
        // ----------------------------------------------------------------

        public SaveData ToSaveData()
        {
            var data = new SaveData
            {
                Version = SaveVersion,
                Entertainment = GetParameter(ParameterId.Entertainment),
                Incident = GetParameter(ParameterId.Incident),
                Politics = GetParameter(ParameterId.Politics),
                Technology = GetParameter(ParameterId.Technology),
                Appearance = GetParameter(ParameterId.Appearance),
                Toughness = GetParameter(ParameterId.Toughness),
                Kindness = GetParameter(ParameterId.Kindness),
                Intelligence = GetParameter(ParameterId.Intelligence),
                Stress = GetParameter(ParameterId.Stress),
                Addiction = GetParameter(ParameterId.Addiction),
                NajimiLovePoint = GetParameter(ParameterId.NajimiLovePoint),
                SumiruLovePoint = GetParameter(ParameterId.SumiruLovePoint),
                RikkaLovePoint = GetParameter(ParameterId.RikkaLovePoint),
                ReiLovePoint = GetParameter(ParameterId.ReiLovePoint),
                CurrentDateString = FormatDate(currentDate),
                HandledEventDateString = HandledEventDate.HasValue ? FormatDate(HandledEventDate.Value) : "",
                DayDoneDateString = DayDoneDate.HasValue ? FormatDate(DayDoneDate.Value) : "",
                DateHeroine = HasDateReservation ? DateHeroine.Value.ToString() : "",
                DateReservedDateString = HasDateReservation ? FormatDate(DateReservedDate.Value) : "",
                Flags = Flags.ToList(),
                LastTopicScenarios = lastTopicScenarios
                    .OrderBy(kv => kv.Key, StringComparer.Ordinal)
                    .Select(kv => kv.Key + "=" + kv.Value)
                    .ToList(),
                FinishedScenarios = finishedScenarios
                    .OrderBy(kv => kv.Key, StringComparer.Ordinal)
                    .Select(kv => new ScenarioRecord { Id = kv.Key, Count = kv.Value.Count, LastDate = FormatDate(kv.Value.LastDate) })
                    .ToList(),
            };
            return data;
        }

        /// <summary>
        /// セーブデータから作る. 読めない値は飛ばして warnings に理由を足す(ゲームは続けられるようにする).
        /// 古いセーブデータ(フラグなどがない)もそのまま読める.
        /// </summary>
        public static GameState FromSaveData(SaveData data, List<string> warnings = null)
        {
            var state = new GameState();
            if (data == null) return state;

            state.SetParameter(ParameterId.Entertainment, data.Entertainment);
            state.SetParameter(ParameterId.Incident, data.Incident);
            state.SetParameter(ParameterId.Politics, data.Politics);
            state.SetParameter(ParameterId.Technology, data.Technology);
            state.SetParameter(ParameterId.Appearance, data.Appearance);
            state.SetParameter(ParameterId.Toughness, data.Toughness);
            state.SetParameter(ParameterId.Kindness, data.Kindness);
            state.SetParameter(ParameterId.Intelligence, data.Intelligence);
            state.SetParameter(ParameterId.Stress, data.Stress);
            state.SetParameter(ParameterId.Addiction, data.Addiction);
            state.SetParameter(ParameterId.NajimiLovePoint, data.NajimiLovePoint);
            state.SetParameter(ParameterId.SumiruLovePoint, data.SumiruLovePoint);
            state.SetParameter(ParameterId.RikkaLovePoint, data.RikkaLovePoint);
            state.SetParameter(ParameterId.ReiLovePoint, data.ReiLovePoint);

            if (TryParseDate(data.CurrentDateString, out var current)) state.CurrentDate = current;
            else warnings?.Add($"日付「{data.CurrentDateString}」を読めないため、開始日にしました");

            if (!string.IsNullOrEmpty(data.HandledEventDateString))
            {
                if (TryParseDate(data.HandledEventDateString, out var handled)) state.HandledEventDate = handled;
                else warnings?.Add($"イベント済みの日付「{data.HandledEventDateString}」を読めないため、飛ばしました");
            }

            if (!string.IsNullOrEmpty(data.DayDoneDateString))
            {
                if (TryParseDate(data.DayDoneDateString, out var done)) state.DayDoneDate = done;
                else warnings?.Add($"行動済みの日付「{data.DayDoneDateString}」を読めないため、飛ばしました");
            }

            if (!string.IsNullOrEmpty(data.DateHeroine) || !string.IsNullOrEmpty(data.DateReservedDateString))
            {
                if (HeroineIds.TryParse(data.DateHeroine, out var heroine) && TryParseDate(data.DateReservedDateString, out var dateDay))
                    state.ReserveDate(heroine, dateDay);
                else
                    warnings?.Add($"デートの予約「{data.DateHeroine} {data.DateReservedDateString}」を読めないため、取り消しました");
            }

            if (data.Flags != null)
            {
                foreach (var flag in data.Flags)
                {
                    if (!state.SetFlag(flag)) warnings?.Add($"フラグ「{flag}」は名前が決まりに合わないため、飛ばしました");
                }
            }

            if (data.LastTopicScenarios != null)
            {
                foreach (var entry in data.LastTopicScenarios)
                {
                    int eq = entry?.IndexOf('=') ?? -1;
                    if (eq <= 0 || eq == entry.Length - 1) continue;
                    state.lastTopicScenarios[entry.Substring(0, eq)] = entry.Substring(eq + 1);
                }
            }

            if (data.FinishedScenarios != null)
            {
                foreach (var r in data.FinishedScenarios)
                {
                    if (r == null || string.IsNullOrEmpty(r.Id)) continue;
                    if (!TryParseDate(r.LastDate, out var last))
                    {
                        warnings?.Add($"シナリオ「{r.Id}」の日付「{r.LastDate}」を読めないため、飛ばしました");
                        continue;
                    }
                    state.finishedScenarios[r.Id] = new Record { Count = Math.Max(1, r.Count), LastDate = last };
                }
            }

            return state;
        }

        public static string FormatDate(DateTime date)
        {
            return date.ToString(DateFormat, CultureInfo.InvariantCulture);
        }

        public static bool TryParseDate(string text, out DateTime date)
        {
            return DateTime.TryParseExact(text, DateFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out date);
        }
    }
}
