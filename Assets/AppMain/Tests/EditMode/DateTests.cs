using System;
using System.Collections.Generic;
using System.Linq;
using AILeadYou.GameData;
using NUnit.Framework;

namespace AILeadYou.Tests
{
    public class DateTableTests
    {
        static readonly string[] SettingHeader = { "ヒロイン", "解禁フラグ", "基本成功率", "好感度係数", "成功時ストレス", "失敗時ストレス", "メモ" };
        static readonly string[] TalkHeader = { "ヒロイン", "種類", "文", "条件", "メモ" };

        internal static List<string[]> Settings(params string[][] body)
        {
            var rows = new List<string[]> { SettingHeader };
            rows.AddRange(body);
            return rows;
        }

        internal static List<string[]> Talks(params string[][] body)
        {
            var rows = new List<string[]> { TalkHeader };
            rows.AddRange(body);
            return rows;
        }

        internal static string[][] AllKinds(string heroine)
        {
            return new[]
            {
                new[] { heroine, "Invite", "今度の休み、出かけない?", "", "" },
                new[] { heroine, "Accept", "いいよ!", "", "" },
                new[] { heroine, "Decline", "ごめん、その日は無理", "", "" },
            };
        }

        [Test]
        public void 設定と会話を読む()
        {
            var errors = new List<string>();
            var table = DateTable.Parse(
                Settings(new[] { "Najimi", "Najimi_DateUnlocked", "30%", "0.5", "-10", "5", "メモ" }),
                Talks(AllKinds("Najimi").Concat(new[] { new[] { "Najimi", "Accept", " 行く行く!\n楽しみ ", "NajimiLovePoint>=50, !A_Flag, Main_01", "" } }).ToArray()),
                errors);

            Assert.IsEmpty(errors);
            var s = table.Find(HeroineId.Najimi);
            Assert.AreEqual("Najimi_DateUnlocked", s.UnlockFlag);
            Assert.AreEqual(30f, s.BaseRate);
            Assert.AreEqual(0.5f, s.LovePointRate);
            Assert.AreEqual(-10f, s.SuccessStress);
            Assert.AreEqual(5f, s.FailureStress);
            Assert.IsNull(table.Find(HeroineId.Rei));

            Assert.AreEqual(4, table.Talks.Count);
            var last = table.Talks[3];
            Assert.AreEqual(DateTalkKind.Accept, last.Kind);
            Assert.AreEqual(" 行く行く!\n楽しみ ", last.Text);
            Assert.AreEqual(3, last.Conditions.Count);
            Assert.AreEqual("Main_01", last.Conditions[2].FinishedScenario);
        }

        [Test]
        public void 会話の種類が足りないとエラー()
        {
            var errors = new List<string>();
            DateTable.Parse(
                Settings(new[] { "Rikka", "Rikka_DateUnlocked", "50", "0", "0", "0", "" }),
                Talks(new[] { "Rikka", "Invite", "あの…", "", "" }),
                errors);
            Assert.That(errors, Has.Some.Contains("Rikka の Accept が1つもありません"));
            Assert.That(errors, Has.Some.Contains("Rikka の Decline が1つもありません"));
        }

        [Test]
        public void 書き間違いはエラー()
        {
            var errors = new List<string>();
            var flags = FlagList.Parse(new List<string[]> { new[] { "フラグ名", "説明" }, new[] { "Najimi_DateUnlocked", "" } }, null);
            DateTable.Parse(
                Settings(
                    new[] { "najimi", "Najimi_DateUnlocked", "30", "0", "0", "0", "" },
                    new[] { "Rei", "Rei_Unknown", "abc", "0", "0", "0", "" }),
                Talks(
                    new[] { "Najimi", "Invitation", "やあ", "", "" },
                    new[] { "Najimi", "Accept", "", "", "" },
                    new[] { "Najimi", "Decline", "むり", "Main_99", "" }),
                errors, new[] { "Main_01" }, flags);

            Assert.That(errors, Has.Some.Contains("「デート」 2行目: ヒロイン「najimi」はいません"));
            Assert.That(errors, Has.Some.Contains("「デート」 3行目: 解禁フラグ: フラグ「Rei_Unknown」はフラグ一覧にありません"));
            Assert.That(errors, Has.Some.Contains("基本成功率「abc」は数で書いてください"));
            Assert.That(errors, Has.Some.Contains("「デートの会話」 2行目: 種類「Invitation」は使えません"));
            Assert.That(errors, Has.Some.Contains("「デートの会話」 3行目: 文が空です"));
            Assert.That(errors, Has.Some.Contains("「デートの会話」 4行目: 条件: シナリオ「Main_99」がありません"));
        }

        [Test]
        public void 列が足りない_知らない列はエラー_条件列は省略できる()
        {
            var errors = new List<string>();
            DateTable.Parse(
                new List<string[]> { new[] { "ヒロイン", "解禁フラグ", "基本成功率" } },
                new List<string[]> { new[] { "ヒロイン", "種類", "文", "相手" } },
                errors);
            Assert.That(errors, Has.Some.Contains("「デート」 1行目: 「好感度係数」の列がありません"));
            Assert.That(errors, Has.Some.Contains("「デートの会話」 1行目: 「相手」という列は使えません"));
            Assert.That(errors, Has.None.Contains("「条件」の列がありません"));
        }

        [Test]
        public void 書き出すと読み直せる()
        {
            var errors = new List<string>();
            var table = DateTable.Parse(
                Settings(new[] { "Sumiru", "Sumiru_DateUnlocked", "20%", "0.25", "-5", "10", "" }),
                Talks(AllKinds("Sumiru").Concat(new[] { new[] { "Sumiru", "Invite", "a,b", "SumiruLovePoint >= 10, !X_Flag", "" } }).ToArray()),
                errors);
            Assert.IsEmpty(errors);

            var settingRows = table.SettingsToRows();
            var talkRows = table.TalksToRows();
            CollectionAssert.AreEqual(new[] { "Sumiru", "Sumiru_DateUnlocked", "20", "0.25", "-5", "10" }, settingRows[1]);
            CollectionAssert.AreEqual(new[] { "Sumiru", "Invite", "a,b", "SumiruLovePoint>=10,!X_Flag" }, talkRows[4]);

            var again = DateTable.Parse(settingRows, talkRows, errors);
            Assert.IsEmpty(errors);
            CollectionAssert.AreEqual(talkRows[4], again.TalksToRows()[4]);
        }
    }

    public class DatePlannerTests
    {
        static readonly DateTime Fri = new DateTime(2025, 4, 11);
        static bool IsHoliday(DateTime d) => d.DayOfWeek == DayOfWeek.Saturday || d.DayOfWeek == DayOfWeek.Sunday || d == new DateTime(2025, 4, 29);

        static DateTable Table(string baseRate, string coef = "0", params string[][] extraTalks)
        {
            var errors = new List<string>();
            var table = DateTable.Parse(
                DateTableTests.Settings(
                    new[] { "Najimi", "Najimi_DateUnlocked", baseRate, coef, "-10", "5", "" },
                    new[] { "Rei", "Rei_DateUnlocked", baseRate, coef, "0", "0", "" }),
                DateTableTests.Talks(DateTableTests.AllKinds("Najimi").Concat(DateTableTests.AllKinds("Rei")).Concat(extraTalks).ToArray()),
                errors);
            Assert.IsEmpty(errors);
            return table;
        }

        static GameState State(DateTime today, params string[] flags)
        {
            var state = new GameState { CurrentDate = today };
            foreach (var f in flags) state.SetFlag(f);
            return state;
        }

        [Test]
        public void 解禁フラグが立ったヒロインだけ誘える()
        {
            var table = Table("50");
            CollectionAssert.IsEmpty(DatePlanner.InvitableHeroines(table, State(Fri)));
            CollectionAssert.AreEqual(new[] { HeroineId.Rei }, DatePlanner.InvitableHeroines(table, State(Fri, "Rei_DateUnlocked")));
            Assert.IsNull(DatePlanner.Invite(table, State(Fri), HeroineId.Najimi, IsHoliday));
        }

        [Test]
        public void 成功率は基本と好感度から決まり0から100に収まる()
        {
            var table = Table("30", "0.5");
            var state = State(Fri);
            var setting = table.Find(HeroineId.Najimi);
            Assert.AreEqual(30f, DatePlanner.SuccessRate(setting, state));
            state.SetParameter(ParameterId.NajimiLovePoint, 40);
            Assert.AreEqual(50f, DatePlanner.SuccessRate(setting, state));
            state.SetParameter(ParameterId.NajimiLovePoint, 200);
            Assert.AreEqual(100f, DatePlanner.SuccessRate(setting, state));
            Assert.AreEqual(0f, DatePlanner.SuccessRate(Table("-20").Find(HeroineId.Najimi), State(Fri)));
        }

        [Test]
        public void OKなら次の休みに予約し_予約中は誘えない()
        {
            var table = Table("100");
            var state = State(Fri, "Najimi_DateUnlocked", "Rei_DateUnlocked");
            var result = DatePlanner.Invite(table, state, HeroineId.Najimi, IsHoliday);

            Assert.IsTrue(result.Accepted);
            Assert.AreEqual(new DateTime(2025, 4, 12), result.ReservedDate);
            Assert.AreEqual("今度の休み、出かけない?", result.InviteText);
            Assert.AreEqual("いいよ!", result.ReplyText);
            Assert.AreEqual(-10f, result.StressChange);
            Assert.AreEqual(HeroineId.Najimi, state.DateHeroine);
            Assert.AreEqual(new DateTime(2025, 4, 12), state.DateReservedDate);

            Assert.IsFalse(DatePlanner.CanInvite(state));
            Assert.IsNull(DatePlanner.Invite(table, state, HeroineId.Rei, IsHoliday));
        }

        [Test]
        public void 断られたら予約しない()
        {
            var table = Table("0");
            var state = State(Fri, "Najimi_DateUnlocked");
            var result = DatePlanner.Invite(table, state, HeroineId.Najimi, IsHoliday);
            Assert.IsFalse(result.Accepted);
            Assert.IsNull(result.ReservedDate);
            Assert.AreEqual("ごめん、その日は無理", result.ReplyText);
            Assert.AreEqual(5f, result.StressChange);
            Assert.IsFalse(state.HasDateReservation);
        }

        [Test]
        public void 次の休みは翌日以降の土日祝()
        {
            Assert.AreEqual(new DateTime(2025, 4, 12), DatePlanner.NextHoliday(Fri, IsHoliday));
            Assert.AreEqual(new DateTime(2025, 4, 13), DatePlanner.NextHoliday(new DateTime(2025, 4, 12), IsHoliday));
            Assert.AreEqual(new DateTime(2025, 4, 19), DatePlanner.NextHoliday(new DateTime(2025, 4, 13), IsHoliday));
            Assert.AreEqual(new DateTime(2025, 4, 29), DatePlanner.NextHoliday(new DateTime(2025, 4, 28), IsHoliday));
        }

        [Test]
        public void 同じ日に誘い直しても結果は同じ()
        {
            var table = Table("50");
            var results = Enumerable.Range(0, 5)
                .Select(_ => DatePlanner.Invite(table, State(Fri, "Najimi_DateUnlocked"), HeroineId.Najimi, IsHoliday).Accepted)
                .Distinct().ToList();
            Assert.AreEqual(1, results.Count);
        }

        [Test]
        public void 会話は条件に合う行から選ぶ()
        {
            var table = Table("100", "0",
                new[] { "Najimi", "Accept", "好感度が高いときの返事", "NajimiLovePoint>=100", "" },
                new[] { "Najimi", "Decline", "フラグがあるときだけ", "Seen_Flag", "" });
            var state = State(Fri);

            // 条件に合わない行は選ばれない.
            for (int seed = 0; seed < 30; seed++)
                Assert.AreEqual("いいよ!", DatePlanner.PickTalk(table, state, HeroineId.Najimi, DateTalkKind.Accept, new Random(seed)).Text);

            // 合えば、どちらも選ばれうる.
            state.SetParameter(ParameterId.NajimiLovePoint, 150);
            var picked = Enumerable.Range(0, 50)
                .Select(seed => DatePlanner.PickTalk(table, state, HeroineId.Najimi, DateTalkKind.Accept, new Random(seed)).Text)
                .Distinct().OrderBy(x => x, StringComparer.Ordinal).ToList();
            CollectionAssert.AreEquivalent(new[] { "いいよ!", "好感度が高いときの返事" }, picked);

            Assert.IsNull(DatePlanner.PickTalk(table, state, HeroineId.Sumiru, DateTalkKind.Accept, new Random(0)));
        }

        [Test]
        public void デートの日と過ぎた予約()
        {
            var state = State(Fri);
            Assert.IsFalse(DatePlanner.IsDateDay(state));
            state.ReserveDate(HeroineId.Rei, new DateTime(2025, 4, 12));
            Assert.IsFalse(DatePlanner.IsDateDay(state));
            state.CurrentDate = new DateTime(2025, 4, 12);
            Assert.IsTrue(DatePlanner.IsDateDay(state));
            state.CurrentDate = new DateTime(2025, 4, 13);
            Assert.IsFalse(DatePlanner.IsDateDay(state));
            Assert.IsTrue(DatePlanner.IsReservationPast(state));
        }

        [Test]
        public void 予約はセーブデータに残る()
        {
            var state = State(Fri);
            state.ReserveDate(HeroineId.Sumiru, new DateTime(2025, 4, 12));
            var data = state.ToSaveData();
            Assert.AreEqual("Sumiru", data.DateHeroine);
            Assert.AreEqual("2025/04/12", data.DateReservedDateString);

            var loaded = GameState.FromSaveData(data);
            Assert.AreEqual(HeroineId.Sumiru, loaded.DateHeroine);
            Assert.AreEqual(new DateTime(2025, 4, 12), loaded.DateReservedDate);

            // 古いセーブデータ(この項目がない)は予約なし.
            Assert.IsFalse(GameState.FromSaveData(new SaveData()).HasDateReservation);

            var warnings = new List<string>();
            var broken = GameState.FromSaveData(new SaveData { DateHeroine = "Nobody", DateReservedDateString = "2025/04/12" }, warnings);
            Assert.IsFalse(broken.HasDateReservation);
            Assert.That(warnings, Has.Some.Contains("デートの予約"));
        }
    }

    public class DateEventTests
    {
        static readonly string[] Header = { "シナリオID", "タイミング", "相手", "確率" };

        static EventTable Parse(out List<string> errors, params string[][] body)
        {
            var rows = new List<string[]> { Header };
            rows.AddRange(body);
            errors = new List<string>();
            return EventTable.Parse(rows, errors);
        }

        [Test]
        public void Dateのイベントは相手のデートでだけ起きる()
        {
            var table = Parse(out var errors,
                new[] { "Date_Najimi_01", "Date", "Najimi", "" },
                new[] { "Date_Rei_01", "Date", "Rei", "" });
            Assert.IsEmpty(errors);
            Assert.AreEqual(HeroineId.Najimi, table.Events[0].Heroine);

            var state = new GameState();
            var sat = new DateTime(2025, 4, 12);
            var ctx = new EventContext { Date = sat, IsHoliday = true, Heroine = HeroineId.Rei };
            Assert.AreEqual("Date_Rei_01", EventSelector.Select(table, state, EventTiming.Date, ctx).ScenarioId);
            ctx.Heroine = HeroineId.Sumiru;
            Assert.IsNull(EventSelector.Select(table, state, EventTiming.Date, ctx));
            // ほかのタイミングでは起きない.
            Assert.IsNull(EventSelector.Select(table, state, EventTiming.Day, new EventContext { Date = sat, IsHoliday = true }));
        }

        [Test]
        public void 相手はDateの行に必ず書き_ほかの行には書けない()
        {
            Parse(out var errors,
                new[] { "Date_Najimi_01", "Date", "", "" },
                new[] { "Main_01", "Day", "Najimi", "" },
                new[] { "Date_Rei_01", "Date", "Zero", "" });
            Assert.That(errors, Has.Some.Contains("2行目: タイミングが Date の行には相手を書いてください"));
            Assert.That(errors, Has.Some.Contains("3行目: 相手はタイミングが Date / NoShow の行にだけ書けます"));
            Assert.That(errors, Has.Some.Contains("4行目: 相手「Zero」はいません"));
        }
    }
}
