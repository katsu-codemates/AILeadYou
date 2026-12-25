using System;
using System.Collections.Generic;
using System.Linq;
using AILeadYou.GameData;
using NUnit.Framework;

namespace AILeadYou.Tests
{
    public class AddictionRuleTests
    {
        static readonly DateTime Sat = new DateTime(2025, 4, 19);

        [Test]
        public void しきい値を超えた分だけ確率が上がる()
        {
            Assert.AreEqual(0f, AddictionRule.WasteChance(100, 100, 1));
            Assert.AreEqual(0f, AddictionRule.WasteChance(30, 100, 1));
            Assert.AreEqual(50f, AddictionRule.WasteChance(150, 100, 1));
            Assert.AreEqual(100f, AddictionRule.WasteChance(200, 100, 1));
            Assert.AreEqual(100f, AddictionRule.WasteChance(200, 100, 5));
        }

        [Test]
        public void 確率0なら起きず_100なら必ず起き_同じ日は同じ結果()
        {
            Assert.IsFalse(AddictionRule.ShouldWaste(100, 100, 1, Sat));
            Assert.IsTrue(AddictionRule.ShouldWaste(200, 100, 1, Sat));
            var results = Enumerable.Range(0, 5).Select(_ => AddictionRule.ShouldWaste(150, 100, 1, Sat)).Distinct().ToList();
            Assert.AreEqual(1, results.Count);

            int hits = Enumerable.Range(0, 1000).Count(i => AddictionRule.ShouldWaste(150, 100, 1, Sat, new Random(i)));
            Assert.That(hits, Is.InRange(420, 580));
        }
    }

    public class WastedEventTests
    {
        static EventTable Parse(out List<string> errors, params string[][] body)
        {
            var rows = new List<string[]> { new[] { "シナリオID", "タイミング", "相手" } };
            rows.AddRange(body);
            errors = new List<string>();
            return EventTable.Parse(rows, errors);
        }

        [Test]
        public void WastedとNoShowを読む()
        {
            var t = Parse(out var errors,
                new[] { "Wasted_01", "Wasted", "" },
                new[] { "NoShow_Najimi_01", "NoShow", "Najimi" });
            Assert.IsEmpty(errors);
            var state = new GameState();
            var sat = new EventContext { Date = new DateTime(2025, 4, 19), IsHoliday = true };
            Assert.AreEqual("Wasted_01", EventSelector.Select(t, state, EventTiming.Wasted, sat).ScenarioId);
            sat.Heroine = HeroineId.Najimi;
            Assert.AreEqual("NoShow_Najimi_01", EventSelector.Select(t, state, EventTiming.NoShow, sat).ScenarioId);
            sat.Heroine = HeroineId.Rei;
            Assert.IsNull(EventSelector.Select(t, state, EventTiming.NoShow, sat));
        }

        [Test]
        public void NoShowには相手が必要で_Wastedには書けない()
        {
            Parse(out var errors,
                new[] { "NoShow_Najimi_01", "NoShow", "" },
                new[] { "Wasted_01", "Wasted", "Najimi" });
            Assert.That(errors, Has.Some.Contains("2行目: タイミングが NoShow の行には相手を書いてください"));
            Assert.That(errors, Has.Some.Contains("3行目: 相手はタイミングが Date / NoShow の行にだけ書けます"));
        }

        [Test]
        public void 誘えるヒロインにDateとNoShowの行がなければエラー()
        {
            var dateErrors = new List<string>();
            var dates = DateTable.Parse(
                DateTableTests.Settings(new[] { "Najimi", "Najimi_DateUnlocked", "50", "0", "-10", "5", "" }),
                DateTableTests.Talks(DateTableTests.AllKinds("Najimi")),
                dateErrors);
            Assert.IsEmpty(dateErrors);

            var onlyDate = Parse(out var e1, new[] { "Date_Najimi_01", "Date", "Najimi" });
            Assert.IsEmpty(e1);
            var errors = new List<string>();
            DateTable.CheckEventCoverage(dates, onlyDate, errors);
            Assert.AreEqual(1, errors.Count);
            StringAssert.Contains("NoShow", errors[0]);

            var both = Parse(out var e2, new[] { "Date_Najimi_01", "Date", "Najimi" }, new[] { "NoShow_Najimi_01", "NoShow", "Najimi" });
            Assert.IsEmpty(e2);
            errors.Clear();
            DateTable.CheckEventCoverage(dates, both, errors);
            Assert.IsEmpty(errors);
        }
    }
}
