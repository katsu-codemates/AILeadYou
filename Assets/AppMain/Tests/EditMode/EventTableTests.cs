using System;
using System.Collections.Generic;
using System.Linq;
using AILeadYou.GameData;
using NUnit.Framework;

namespace AILeadYou.Tests
{
    public class EventTableTests
    {
        static readonly string[] Header =
        {
            "シナリオID", "タイミング", "日付", "曜日", "必要な終了済み", "必要なフラグ", "立っていてはいけないフラグ",
            "パラメータ条件", "確率", "グループ", "間隔", "回数", "優先度", "メモ",
        };

        static List<string[]> Rows(params string[][] body)
        {
            var rows = new List<string[]> { Header };
            rows.AddRange(body);
            return rows;
        }

        static string[] Row(string id, string timing, string date = "", string days = "", string reqScenarios = "",
                            string reqFlags = "", string ngFlags = "", string param = "", string prob = "",
                            string group = "", string interval = "", string count = "", string priority = "", string memo = "")
        {
            return new[] { id, timing, date, days, reqScenarios, reqFlags, ngFlags, param, prob, group, interval, count, priority, memo };
        }

        static EventTable Parse(List<string[]> rows, out List<string> errors)
        {
            errors = new List<string>();
            return EventTable.Parse(rows, errors);
        }

        [Test]
        public void すべての列を読む()
        {
            var table = Parse(Rows(
                Row("WalkHome_Najimi_01", "AfterSchool", "4/19-4/30", "Weekday,Fri", "Main_01,Main_02", "A_Flag",
                    "B_Flag", "NajimiLovePoint>=50, Stress<100", "15", "WalkHome", "7", "1", "3", "メモ")), out var errors);

            Assert.IsEmpty(errors);
            var ev = table.Events.Single();
            Assert.AreEqual("WalkHome_Najimi_01", ev.ScenarioId);
            Assert.AreEqual(EventTiming.AfterSchool, ev.Timing);
            Assert.AreEqual("4/19-4/30", ev.Dates.ToString());
            Assert.IsTrue(ev.Days.Weekday);
            Assert.IsTrue(ev.Days.DaysOfWeek.Contains(DayOfWeek.Friday));
            CollectionAssert.AreEqual(new[] { "Main_01", "Main_02" }, ev.RequiredScenarios);
            CollectionAssert.AreEqual(new[] { "A_Flag" }, ev.RequiredFlags);
            CollectionAssert.AreEqual(new[] { "B_Flag" }, ev.ForbiddenFlags);
            Assert.AreEqual(2, ev.ParameterConditions.Count);
            Assert.AreEqual(ParameterId.NajimiLovePoint, ev.ParameterConditions[0].Parameter);
            Assert.AreEqual(">=", ev.ParameterConditions[0].Operator);
            Assert.AreEqual(50f, ev.ParameterConditions[0].Value);
            Assert.AreEqual(15, ev.Probability);
            Assert.AreEqual("WalkHome", ev.Group);
            Assert.AreEqual(7, ev.IntervalDays);
            Assert.AreEqual(1, ev.MaxCount);
            Assert.AreEqual(3, ev.Priority);
            Assert.AreEqual(2, ev.Row);
        }

        [Test]
        public void 空の列は条件なし()
        {
            var ev = Parse(Rows(Row("Main_01", "Day")), out var errors).Events.Single();
            Assert.IsEmpty(errors);
            Assert.IsNull(ev.Dates);
            Assert.IsNull(ev.Days);
            Assert.AreEqual(100, ev.Probability);
            Assert.AreEqual(0, ev.MaxCount);
            Assert.AreEqual("Main_01", ev.GroupKey);
        }

        [Test]
        public void 列の順番を入れ替えても読める_足りない列は空()
        {
            var rows = new List<string[]>
            {
                new[] { "タイミング", "シナリオID", "確率" },
                new[] { "Day", "Main_01", "50" },
            };
            var ev = Parse(rows, out var errors).Events.Single();
            Assert.IsEmpty(errors);
            Assert.AreEqual("Main_01", ev.ScenarioId);
            Assert.AreEqual(50, ev.Probability);
        }

        [Test]
        public void 知らない列とシナリオIDの列がないとエラー()
        {
            Parse(new List<string[]> { new[] { "シナリオID", "タイミング", "天気" } }, out var errors);
            StringAssert.Contains("天気", errors.Single());

            Parse(new List<string[]> { new[] { "タイミング" } }, out errors);
            StringAssert.Contains("シナリオID", errors.Single());
        }

        [Test]
        public void シャープで始まる見出しとメモだけの行は読まない()
        {
            var rows = new List<string[]>
            {
                new[] { "シナリオID", "タイミング", "#下書き", "メモ" },
                new[] { "", "", "なんでも", "メモだけ" },
                new[] { "Main_01", "Day", "なんでも", "" },
            };
            var table = Parse(rows, out var errors);
            Assert.IsEmpty(errors);
            Assert.AreEqual(1, table.Events.Count);
        }

        [Test]
        public void Excelが日付に変えたセル_シリアル値_も読める()
        {
            // 45755 = 2025/4/8
            var ev = Parse(Rows(Row("Main_01", "Day", "45755")), out var errors).Events.Single();
            Assert.IsEmpty(errors);
            Assert.AreEqual("4/8", ev.Dates.ToString());
        }

        [TestCase("15", 15)]
        [TestCase("15%", 15)]
        [TestCase("0.15", 15)]
        [TestCase("1", 1)]
        [TestCase("100", 100)]
        [TestCase("0", 0)]
        public void 確率の書き方(string text, int expected)
        {
            var ev = Parse(Rows(Row("Main_01", "Day", prob: text)), out var errors).Events.Single();
            Assert.IsEmpty(errors);
            Assert.AreEqual(expected, ev.Probability);
        }

        [Test]
        public void 間違いは行番号つきでまとめて出し_その行は読まない()
        {
            var table = Parse(Rows(
                Row("Main_1", "Day"),
                Row("Main_02", "Morning"),
                Row("Main_03", "Day", date: "4/31"),
                Row("Main_04", "Day", days: "土"),
                Row("Main_05", "Day", param: "魅力>=10"),
                Row("Main_06", "Day", param: "Charm>=10"),
                Row("Main_07", "Day", prob: "150"),
                Row("Main_08", "Day", reqFlags: "フラグ"),
                Row("Main_09", "Day", interval: "-1"),
                Row("Main_10", "Day"),
                Row("Main_10", "Day")), out var errors);

            Assert.AreEqual(10, errors.Count, string.Join("\n", errors));
            StringAssert.StartsWith("2行目", errors[0]);
            StringAssert.StartsWith("12行目", errors[9]);
            CollectionAssert.AreEqual(new[] { "Main_10" }, table.Events.Select(e => e.ScenarioId));
        }

        [Test]
        public void シナリオとフラグの一覧で確かめる()
        {
            var flags = FlagList.Parse(new List<string[]> { new[] { "フラグ名", "説明" }, new[] { "A_Flag", "" } }, null);
            var errors = new List<string>();
            EventTable.Parse(Rows(
                Row("Main_01", "Day", reqScenarios: "Main_02", reqFlags: "A_Flag"),
                Row("Main_03", "Day"),
                Row("Main_02", "Day", ngFlags: "B_Flag")),
                errors, new[] { "Main_01", "Main_02" }, flags);

            Assert.AreEqual(2, errors.Count, string.Join("\n", errors));
            StringAssert.StartsWith("3行目", errors[0]);
            StringAssert.Contains("Main_03", errors[0]);
            StringAssert.StartsWith("4行目", errors[1]);
            StringAssert.Contains("B_Flag", errors[1]);
        }

        [Test]
        public void 書き出すとそろった形になり_読み直すと同じ()
        {
            var table = Parse(Rows(
                Row("Main_01", "Day", "45755", "Sat, Sun", "", "", "", "Kindness >= 40", "0.15", "", "", "1", "10")), out var errors);
            Assert.IsEmpty(errors);

            var rows = table.ToRows();
            CollectionAssert.AreEqual(
                new[] { "Main_01", "Day", "", "4/8", "Sat,Sun", "", "", "", "", "Kindness>=40", "15", "", "", "1", "10" }, rows[1]);

            var again = EventTable.Parse(rows, errors);
            Assert.IsEmpty(errors);
            CollectionAssert.AreEqual(rows[1], again.ToRows()[1]);
        }
    }

    public class EventSelectorTests
    {
        static EventTable Table(params string[][] body)
        {
            var rows = new List<string[]>
            {
                new[] { "シナリオID", "タイミング", "日付", "曜日", "必要な終了済み", "必要なフラグ", "立っていてはいけないフラグ",
                        "パラメータ条件", "確率", "グループ", "間隔", "回数", "優先度" },
            };
            rows.AddRange(body);
            var errors = new List<string>();
            var table = EventTable.Parse(rows, errors);
            Assert.IsEmpty(errors, string.Join("\n", errors));
            return table;
        }

        static string[] Row(string id, string timing = "Day", string date = "", string days = "", string reqScenarios = "",
                            string reqFlags = "", string ngFlags = "", string param = "", string prob = "",
                            string group = "", string interval = "", string count = "", string priority = "")
        {
            return new[] { id, timing, date, days, reqScenarios, reqFlags, ngFlags, param, prob, group, interval, count, priority };
        }

        static readonly DateTime Tue = new DateTime(2025, 4, 8);
        static readonly DateTime Sat = new DateTime(2025, 4, 12);

        static string Pick(EventTable t, GameState s, DateTime d, bool holiday = false, EventTiming timing = EventTiming.Day)
        {
            return EventSelector.Select(t, s, timing, d, holiday)?.ScenarioId;
        }

        [Test]
        public void 日付と期間()
        {
            var t = Table(Row("Main_01", date: "4/8"), Row("Main_02", date: "4/10-4/20"));
            var s = new GameState();
            Assert.AreEqual("Main_01", Pick(t, s, Tue));
            Assert.IsNull(Pick(t, s, new DateTime(2025, 4, 9)));
            Assert.AreEqual("Main_02", Pick(t, s, Sat));
            Assert.AreEqual("Main_02", Pick(t, s, new DateTime(2025, 4, 20)));
            Assert.IsNull(Pick(t, s, new DateTime(2025, 4, 21)));
        }

        [Test]
        public void 年をまたぐ期間()
        {
            var t = Table(Row("Winter_01", date: "12/20-1/10"));
            var s = new GameState();
            Assert.AreEqual("Winter_01", Pick(t, s, new DateTime(2025, 12, 31)));
            Assert.AreEqual("Winter_01", Pick(t, s, new DateTime(2026, 1, 5)));
            Assert.IsNull(Pick(t, s, new DateTime(2026, 1, 11)));
        }

        [Test]
        public void 曜日と平日休日()
        {
            var t = Table(Row("Holiday_01", days: "Holiday"));
            var s = new GameState();
            Assert.AreEqual("Holiday_01", Pick(t, s, Sat, holiday: true));
            // 祝日の火曜も休日.
            Assert.AreEqual("Holiday_01", Pick(t, s, Tue, holiday: true));
            Assert.IsNull(Pick(t, s, Tue, holiday: false));

            var t2 = Table(Row("Tuesday_01", days: "Tue"), Row("Weekday_01", days: "Weekday"));
            Assert.AreEqual("Tuesday_01", Pick(t2, s, Tue));
            Assert.AreEqual("Weekday_01", Pick(t2, s, new DateTime(2025, 4, 9)));
            Assert.IsNull(Pick(t2, s, Sat, holiday: true));
        }

        [Test]
        public void 終了済み_フラグ_パラメータの条件()
        {
            var t = Table(Row("Najimi_01", reqScenarios: "Main_01", reqFlags: "A_Flag", ngFlags: "B_Flag",
                              param: "NajimiLovePoint>=50,Stress<100"));
            var s = new GameState();
            s.SetParameter(ParameterId.NajimiLovePoint, 50);
            s.SetFlag("A_Flag");
            Assert.IsNull(Pick(t, s, Sat), "Main_01を見ていない");

            s.MarkScenarioFinished("Main_01");
            Assert.AreEqual("Najimi_01", Pick(t, s, Sat));

            s.SetFlag("B_Flag");
            Assert.IsNull(Pick(t, s, Sat), "立っていてはいけないフラグ");
            s.SetFlag("B_Flag", false);

            s.SetParameter(ParameterId.Stress, 100);
            Assert.IsNull(Pick(t, s, Sat), "Stress<100");
            s.SetParameter(ParameterId.Stress, 0);

            s.SetFlag("A_Flag", false);
            Assert.IsNull(Pick(t, s, Sat), "必要なフラグ");
        }

        [Test]
        public void 回数の上限()
        {
            var t = Table(Row("Main_01", count: "1"), Row("Repeat_01", count: "2", priority: "-1"));
            var s = new GameState();
            Assert.AreEqual("Main_01", Pick(t, s, Sat));
            s.MarkScenarioFinished("Main_01");
            Assert.AreEqual("Repeat_01", Pick(t, s, Sat));
            s.MarkScenarioFinished("Repeat_01");
            s.MarkScenarioFinished("Repeat_01");
            Assert.IsNull(Pick(t, s, Sat));
        }

        [Test]
        public void グループ内の間隔_週1回まで()
        {
            var t = Table(
                Row("WalkHome_Najimi_01", "AfterSchool", group: "WalkHome", interval: "7"),
                Row("WalkHome_Rikka_01", "AfterSchool", group: "WalkHome", interval: "7"));
            var s = new GameState { CurrentDate = Tue };
            s.MarkScenarioFinished("WalkHome_Najimi_01");

            // 同じグループなので、律花の方も7日たつまで起きない.
            Assert.IsNull(Pick(t, s, new DateTime(2025, 4, 14), timing: EventTiming.AfterSchool));
            Assert.AreEqual("WalkHome_Najimi_01", Pick(t, s, new DateTime(2025, 4, 15), timing: EventTiming.AfterSchool));
        }

        [Test]
        public void グループが空ならシナリオごとに間隔を数える()
        {
            var t = Table(Row("A_01", interval: "3", priority: "1"), Row("B_01", interval: "3"));
            var s = new GameState { CurrentDate = Tue };
            s.MarkScenarioFinished("A_01");
            Assert.AreEqual("B_01", Pick(t, s, new DateTime(2025, 4, 9)));
            Assert.AreEqual("A_01", Pick(t, s, new DateTime(2025, 4, 11)));
        }

        [Test]
        public void タイミングが違うイベントは選ばない()
        {
            var t = Table(Row("WalkHome_Najimi_01", "AfterSchool"));
            Assert.IsNull(Pick(t, new GameState(), Tue));
            Assert.AreEqual("WalkHome_Najimi_01", Pick(t, new GameState(), Tue, timing: EventTiming.AfterSchool));
        }

        [Test]
        public void 優先度の高いものを1つだけ_同じなら上の行()
        {
            var t = Table(Row("Low_01", priority: "1"), Row("High_01", priority: "5"), Row("High_02", priority: "5"));
            Assert.AreEqual("High_01", Pick(t, new GameState(), Sat));
        }

        [Test]
        public void 確率0は起きず_外れたら次の候補()
        {
            var t = Table(Row("Never_01", prob: "0", priority: "9"), Row("Main_01"));
            Assert.AreEqual("Main_01", Pick(t, new GameState(), Sat));
        }

        [Test]
        public void 確率はおおよそ指定どおりで_同じ日なら同じ結果()
        {
            var t = Table(Row("WalkHome_Najimi_01", "AfterSchool", prob: "15"));
            var s = new GameState();
            int hits = 0;
            var start = new DateTime(2025, 4, 1);
            for (int i = 0; i < 2000; i++)
            {
                var d = start.AddDays(i);
                var first = Pick(t, s, d, timing: EventTiming.AfterSchool);
                Assert.AreEqual(first, Pick(t, s, d, timing: EventTiming.AfterSchool));
                if (first != null) hits++;
            }
            Assert.That(hits, Is.InRange(200, 400), $"2000日中 {hits} 回");
        }

        [Test]
        public void 乱数を渡すとそれを使う()
        {
            var t = Table(Row("Main_01", prob: "50"));
            int hits = Enumerable.Range(0, 1000).Count(i => EventSelector.Select(t, new GameState(), EventTiming.Day, Sat, true, new Random(i)) != null);
            Assert.That(hits, Is.InRange(400, 600));
        }
    }

    public class EventPlaceAndHolidayTests
    {
        static readonly string[] Header = { "シナリオID", "タイミング", "曜日", "場所", "確率" };

        static EventTable Parse(out List<string> errors, params string[][] body)
        {
            var rows = new List<string[]> { Header };
            rows.AddRange(body);
            errors = new List<string>();
            return EventTable.Parse(rows, errors);
        }

        static EventTable Table(params string[][] body)
        {
            var table = Parse(out var errors, body);
            Assert.IsEmpty(errors, string.Join("\n", errors));
            return table;
        }

        static readonly DateTime Mon = new DateTime(2025, 4, 7);
        static readonly DateTime Sat = new DateTime(2025, 4, 12);
        static readonly DateTime ShowaDay = new DateTime(2025, 4, 29); // 火曜の祝日

        static string Pick(EventTable t, EventTiming timing, DateTime date, bool holiday, bool publicHoliday = false, PlaceId? place = null)
        {
            var ctx = new EventContext { Date = date, IsHoliday = holiday, IsPublicHoliday = publicHoliday, Place = place };
            return EventSelector.Select(t, new GameState(), timing, ctx)?.ScenarioId;
        }

        [Test]
        public void 場所を書いたOutingはその場所でだけ起きる()
        {
            var t = Table(new[] { "Outing_Rikka_01", "Outing", "Sun", "Gym", "" },
                          new[] { "Outing_Any_01", "Outing", "", "", "" });
            var sun = Sat.AddDays(1);
            Assert.AreEqual("Outing_Rikka_01", Pick(t, EventTiming.Outing, sun, true, place: PlaceId.Gym));
            Assert.AreEqual("Outing_Any_01", Pick(t, EventTiming.Outing, sun, true, place: PlaceId.Museum));
            Assert.AreEqual("Outing_Any_01", Pick(t, EventTiming.Outing, Sat, true, place: PlaceId.Gym));
        }

        [Test]
        public void 場所は複数書ける()
        {
            var t = Table(new[] { "Outing_Najimi_01", "Outing", "", "Amusement, Park", "" });
            CollectionAssert.AreEqual(new[] { PlaceId.Amusement, PlaceId.Park }, t.Events[0].Places);
            Assert.AreEqual("Outing_Najimi_01", Pick(t, EventTiming.Outing, Sat, true, place: PlaceId.Park));
            Assert.IsNull(Pick(t, EventTiming.Outing, Sat, true, place: PlaceId.Zoo));
            Assert.IsNull(Pick(t, EventTiming.Outing, Sat, true));
            Assert.AreEqual("Amusement,Park", t.ToRows()[1][5]);
        }

        [Test]
        public void 場所の書き間違いとOuting以外の場所はエラー()
        {
            Parse(out var errors, new[] { "Outing_01", "Outing", "", "AmusementPark", "" });
            Assert.That(errors, Has.Some.Contains("場所「AmusementPark」はありません"));

            Parse(out errors, new[] { "WalkHome_01", "AfterSchool", "", "Gym", "" });
            Assert.That(errors, Has.Some.Contains("Outing の行にだけ"));
        }

        [Test]
        public void 放課後は学校のある日だけ()
        {
            var t = Table(new[] { "WalkHome_Najimi_01", "AfterSchool", "", "", "" });
            Assert.AreEqual("WalkHome_Najimi_01", Pick(t, EventTiming.AfterSchool, Mon, false));
            Assert.IsNull(Pick(t, EventTiming.AfterSchool, Sat, true));
            Assert.IsNull(Pick(t, EventTiming.AfterSchool, ShowaDay, true, true));
        }

        [Test]
        public void PublicHolidayは祝日だけ()
        {
            var t = Table(new[] { "Outing_Rei_01", "Outing", "PublicHoliday", "Museum", "" });
            Assert.AreEqual("Outing_Rei_01", Pick(t, EventTiming.Outing, ShowaDay, true, true, PlaceId.Museum));
            Assert.IsNull(Pick(t, EventTiming.Outing, Sat, true, false, PlaceId.Museum));
            Assert.AreEqual("PublicHoliday", t.ToRows()[1][4]);
        }

        [Test]
        public void 行動済みの日付をセーブデータに残す()
        {
            var state = new GameState { CurrentDate = Mon };
            Assert.IsFalse(state.IsTodayDone);
            state.DayDoneDate = Mon;
            Assert.IsTrue(state.IsTodayDone);

            var loaded = GameState.FromSaveData(state.ToSaveData());
            Assert.AreEqual(Mon, loaded.DayDoneDate);
            Assert.IsTrue(loaded.IsTodayDone);

            loaded.CurrentDate = Mon.AddDays(1);
            Assert.IsFalse(loaded.IsTodayDone);

            // 古いセーブデータ(この項目がない)はそのまま読める.
            Assert.IsNull(GameState.FromSaveData(new SaveData()).DayDoneDate);
        }
    }
}
