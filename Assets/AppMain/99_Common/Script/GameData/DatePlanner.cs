using System;
using System.Collections.Generic;
using System.Linq;

namespace AILeadYou.GameData
{
    /// <summary>誘った結果.</summary>
    public class DateInviteResult
    {
        public HeroineId Heroine;
        /// <summary>OKをもらえたか.</summary>
        public bool Accepted;
        /// <summary>そのときの成功率(%).</summary>
        public float SuccessRate;
        /// <summary>予約した日(OKのとき).</summary>
        public DateTime? ReservedDate;
        /// <summary>自分の誘い文.</summary>
        public string InviteText;
        /// <summary>相手の返事.</summary>
        public string ReplyText;
        /// <summary>ストレスの増減(設定の成功時・失敗時ストレス).</summary>
        public float StressChange;
    }

    /// <summary>
    /// デートに誘う・予約する・当日を決めるための計算. Unityに依存しない.
    ///
    /// ・誘えるのは「デート」シートにあって解禁フラグが立っているヒロインだけ
    /// ・予約は1つだけ. 予約があるあいだは誘えない
    /// ・成功率(%) = 基本成功率 + 好感度 × 好感度係数 (0〜100に収める)
    /// ・OKなら次の土日祝に予約する
    /// ・誘い文と返事は「デートの会話」シートから、条件に合う行を同じ確率で1つ選ぶ
    /// 乱数は日付とヒロインから決まるので、同じ日にやり直しても結果は変わらない.
    /// </summary>
    public static class DatePlanner
    {
        /// <summary>デートに誘えるヒロイン(「デート」シートの順).</summary>
        public static List<HeroineId> InvitableHeroines(DateTable table, GameState state)
        {
            if (table == null || state == null) return new List<HeroineId>();
            return table.Settings.Where(s => state.HasFlag(s.UnlockFlag)).Select(s => s.Heroine).ToList();
        }

        /// <summary>今デートに誘えるか(予約がないか).</summary>
        public static bool CanInvite(GameState state) => state != null && !state.HasDateReservation;

        /// <summary>成功率(%. 0〜100).</summary>
        public static float SuccessRate(DateSetting setting, GameState state)
        {
            if (setting == null || state == null) return 0f;
            float rate = setting.BaseRate + state.GetParameter(HeroineIds.LovePoint(setting.Heroine)) * setting.LovePointRate;
            return Math.Max(0f, Math.Min(100f, rate));
        }

        /// <summary>
        /// from の次の日から数えて最初の土日祝.
        /// </summary>
        /// <param name="isHoliday">その日が土日祝か</param>
        public static DateTime NextHoliday(DateTime from, Func<DateTime, bool> isHoliday)
        {
            var day = from.Date.AddDays(1);
            // 土日は必ず7日以内に来る.
            for (int i = 0; i < 7 && !isHoliday(day); i++) day = day.AddDays(1);
            return day;
        }

        /// <summary>
        /// 誘う. 成否を決め、OKなら予約する(state を変える). ストレスは変えないので、呼んだ側で StressChange を足す.
        /// 誘えないとき(設定がない・解禁されていない・予約がある)は null.
        /// </summary>
        /// <param name="isHoliday">その日が土日祝か(予約日を決めるのに使う)</param>
        /// <param name="random">null なら日付とヒロインから決まる乱数を使う</param>
        public static DateInviteResult Invite(DateTable table, GameState state, HeroineId heroine,
                                              Func<DateTime, bool> isHoliday, Random random = null)
        {
            if (table == null || state == null || isHoliday == null) return null;
            var setting = table.Find(heroine);
            if (setting == null || !state.HasFlag(setting.UnlockFlag) || !CanInvite(state)) return null;

            var today = state.CurrentDate;
            random = random ?? RandomFor(today, heroine);

            float rate = SuccessRate(setting, state);
            // 100%なら必ず、0%なら必ず失敗. それ以外は 0〜100 のくじ.
            bool accepted = rate >= 100f || (rate > 0f && random.NextDouble() * 100.0 < rate);

            var result = new DateInviteResult
            {
                Heroine = heroine,
                Accepted = accepted,
                SuccessRate = rate,
                InviteText = PickTalk(table, state, heroine, DateTalkKind.Invite, random)?.Text ?? "",
                ReplyText = PickTalk(table, state, heroine, accepted ? DateTalkKind.Accept : DateTalkKind.Decline, random)?.Text ?? "",
                StressChange = accepted ? setting.SuccessStress : setting.FailureStress,
            };

            if (accepted)
            {
                var day = NextHoliday(today, isHoliday);
                state.ReserveDate(heroine, day);
                result.ReservedDate = day;
            }
            return result;
        }

        /// <summary>
        /// 会話を1つ選ぶ. 条件に合う行の中から同じ確率で選ぶ(なければ null).
        /// </summary>
        public static DateTalk PickTalk(DateTable table, GameState state, HeroineId heroine, DateTalkKind kind, Random random)
        {
            if (table == null || state == null) return null;
            var candidates = table.Talks
                .Where(t => t.Heroine == heroine && t.Kind == kind && ScenarioCondition.All(t.Conditions, state))
                .ToList();
            if (candidates.Count == 0) return null;
            if (candidates.Count == 1) return candidates[0];
            return candidates[(random ?? new Random()).Next(candidates.Count)];
        }

        /// <summary>今日がデートの日か.</summary>
        public static bool IsDateDay(GameState state)
        {
            return state != null && state.HasDateReservation && state.DateReservedDate.Value.Date == state.CurrentDate;
        }

        /// <summary>予約の日を過ぎているか(セーブの読み込みなどで飛ばしてしまったとき).</summary>
        public static bool IsReservationPast(GameState state)
        {
            return state != null && state.HasDateReservation && state.DateReservedDate.Value.Date < state.CurrentDate;
        }

        /// <summary>日付とヒロインから決まる乱数.</summary>
        public static Random RandomFor(DateTime date, HeroineId heroine)
        {
            int seed = date.Year * 10000 + date.Month * 100 + date.Day;
            return new Random(seed * 37 + 1000 + (int)heroine);
        }
    }
}
