using System;
using System.Collections.Generic;
using System.Linq;
using AILeadYou.GameData;
using NUnit.Framework;

namespace AILeadYou.Tests
{
    public class GameStateTests
    {
        [Test]
        public void 新しいゲームの初期値()
        {
            var s = new GameState();
            Assert.AreEqual(GameState.StartDate, s.CurrentDate);
            Assert.IsNull(s.HandledEventDate);
            Assert.AreEqual(25f, s.GetParameter(ParameterId.Entertainment));
            Assert.AreEqual(25f, s.GetParameter(ParameterId.Technology));
            Assert.AreEqual(0f, s.GetParameter(ParameterId.Appearance));
            Assert.AreEqual(0f, s.GetParameter(ParameterId.NajimiLovePoint));
            Assert.IsEmpty(s.Flags);
        }

        [Test]
        public void パラメータは0から上限に収める()
        {
            var s = new GameState();
            s.SetParameter(ParameterId.Kindness, 250f);
            s.SetParameter(ParameterId.Stress, -5f);
            s.SetParameter(ParameterId.Politics, 120f);
            s.SetParameter(ParameterId.ReiLovePoint, 999f);
            Assert.AreEqual(200f, s.GetParameter(ParameterId.Kindness));
            Assert.AreEqual(0f, s.GetParameter(ParameterId.Stress));
            Assert.AreEqual(100f, s.GetParameter(ParameterId.Politics));
            Assert.AreEqual(200f, s.GetParameter(ParameterId.ReiLovePoint));
        }

        [Test]
        public void フラグを立てて下ろす()
        {
            var s = new GameState();
            Assert.IsTrue(s.SetFlag("Najimi_ContactExchanged"));
            Assert.IsTrue(s.HasFlag("Najimi_ContactExchanged"));
            Assert.IsFalse(s.HasFlag("najimi_contactexchanged"));

            s.SetFlag("Najimi_ContactExchanged", false);
            Assert.IsFalse(s.HasFlag("Najimi_ContactExchanged"));
        }

        [Test]
        public void 決まりに合わないフラグ名は立てない()
        {
            var s = new GameState();
            Assert.IsFalse(s.SetFlag("なじみ_連絡先"));
            Assert.IsFalse(s.SetFlag(""));
            Assert.IsFalse(s.SetFlag(null));
            Assert.IsEmpty(s.Flags);
        }

        [Test]
        public void 終わったシナリオを回数と日付で記録する()
        {
            var s = new GameState { CurrentDate = new DateTime(2025, 4, 8) };
            Assert.IsFalse(s.IsScenarioFinished("Main_01"));
            Assert.AreEqual(0, s.GetScenarioFinishCount("Main_01"));
            Assert.IsNull(s.GetScenarioLastFinishedDate("Main_01"));

            s.MarkScenarioFinished("Main_01");
            s.CurrentDate = new DateTime(2025, 4, 12);
            s.MarkScenarioFinished("Main_01");

            Assert.IsTrue(s.IsScenarioFinished("Main_01"));
            Assert.AreEqual(2, s.GetScenarioFinishCount("Main_01"));
            Assert.AreEqual(new DateTime(2025, 4, 12), s.GetScenarioLastFinishedDate("Main_01"));
        }

        [Test]
        public void 種類ごとに最後に見た日付を引ける()
        {
            var s = new GameState { CurrentDate = new DateTime(2025, 4, 8) };
            s.MarkScenarioFinished("WalkHome_Najimi_01");
            s.CurrentDate = new DateTime(2025, 4, 15);
            s.MarkScenarioFinished("WalkHome_Rikka_01");
            s.CurrentDate = new DateTime(2025, 4, 20);
            s.MarkScenarioFinished("Main_02");

            Assert.AreEqual(new DateTime(2025, 4, 15), s.GetLastFinishedDate(id => id.StartsWith("WalkHome_")));
            Assert.AreEqual(new DateTime(2025, 4, 20), s.GetLastFinishedDate(null));
            Assert.IsNull(s.GetLastFinishedDate(id => id.StartsWith("Date_")));
        }

        [Test]
        public void 日付は時刻を持たない()
        {
            var s = new GameState { CurrentDate = new DateTime(2025, 5, 1, 13, 45, 0) };
            Assert.AreEqual(new DateTime(2025, 5, 1), s.CurrentDate);
        }

        [Test]
        public void セーブデータにして戻すと同じ状態になる()
        {
            var s = new GameState { CurrentDate = new DateTime(2025, 6, 7), HandledEventDate = new DateTime(2025, 6, 1) };
            s.SetParameter(ParameterId.Entertainment, 40f);
            s.SetParameter(ParameterId.Incident, 30f);
            s.SetParameter(ParameterId.Politics, 20f);
            s.SetParameter(ParameterId.Technology, 10f);
            s.SetParameter(ParameterId.Addiction, 123.5f);
            s.SetParameter(ParameterId.RikkaLovePoint, 42f);
            s.SetFlag("B_Flag");
            s.SetFlag("A_Flag");
            s.MarkScenarioFinished("Main_01");
            s.MarkScenarioFinished("Main_01");

            var data = s.ToSaveData();
            Assert.AreEqual("2025/06/07", data.CurrentDateString);
            Assert.AreEqual("2025/06/01", data.HandledEventDateString);
            CollectionAssert.AreEqual(new[] { "A_Flag", "B_Flag" }, data.Flags);

            var warnings = new List<string>();
            var r = GameState.FromSaveData(data, warnings);
            Assert.IsEmpty(warnings);
            Assert.AreEqual(s.CurrentDate, r.CurrentDate);
            Assert.AreEqual(s.HandledEventDate, r.HandledEventDate);
            foreach (var id in ParameterIds.All) Assert.AreEqual(s.GetParameter(id), r.GetParameter(id), id.ToString());
            CollectionAssert.AreEqual(s.Flags.ToList(), r.Flags.ToList());
            Assert.AreEqual(2, r.GetScenarioFinishCount("Main_01"));
            Assert.AreEqual(new DateTime(2025, 6, 7), r.GetScenarioLastFinishedDate("Main_01"));
        }

        [Test]
        public void 古いセーブデータ_フラグなし_も読める()
        {
            // 前のバージョンのセーブデータには Flags / FinishedScenarios / Version がない.
            var old = new SaveData
            {
                CurrentDateString = "2025/04/12",
                HandledEventDateString = "",
                Flags = null,
                FinishedScenarios = null,
                Appearance = 10f,
            };
            var warnings = new List<string>();
            var s = GameState.FromSaveData(old, warnings);
            Assert.IsEmpty(warnings);
            Assert.AreEqual(new DateTime(2025, 4, 12), s.CurrentDate);
            Assert.IsNull(s.HandledEventDate);
            Assert.AreEqual(10f, s.GetParameter(ParameterId.Appearance));
            Assert.IsEmpty(s.Flags);
        }

        [Test]
        public void 読めない値は飛ばして警告を出す()
        {
            var data = new SaveData
            {
                CurrentDateString = "4月12日",
                Flags = new List<string> { "Ok_Flag", "だめ" },
                FinishedScenarios = new List<ScenarioRecord>
                {
                    new ScenarioRecord { Id = "Main_01", Count = 1, LastDate = "bad" },
                    new ScenarioRecord { Id = "Main_02", Count = 0, LastDate = "2025/04/06" },
                },
            };
            var warnings = new List<string>();
            var s = GameState.FromSaveData(data, warnings);

            Assert.AreEqual(3, warnings.Count);
            Assert.AreEqual(GameState.StartDate, s.CurrentDate);
            Assert.IsTrue(s.HasFlag("Ok_Flag"));
            Assert.IsFalse(s.IsScenarioFinished("Main_01"));
            // 回数0で記録されていても、記録がある以上は1回見たことにする.
            Assert.AreEqual(1, s.GetScenarioFinishCount("Main_02"));
        }

        [Test]
        public void nullのセーブデータは新しいゲーム()
        {
            var s = GameState.FromSaveData(null);
            Assert.AreEqual(GameState.StartDate, s.CurrentDate);
        }
    }
}
