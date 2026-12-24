using System;
using System.Collections.Generic;
using System.Linq;
using AILeadYou.GameData;
using NUnit.Framework;

namespace AILeadYou.Tests
{
    public class TopicChoiceScriptTests
    {
        static readonly string[] Header = { "場所", "キャラ", "内容", "左", "中央", "右", "演出", "効果音", "BGM", "命令", "命令の中身" };

        static string[] C(string command, string argument = "") => new[] { "", "", "", "", "", "", "", "", "", command, argument };
        static string[] O(string text, string topic = "") => new[] { "", "", text, "", "", "", "", "", "", "Option", topic };
        static string[] L(string talk) => new[] { "", "1", talk, "", "", "", "", "", "", "", "" };

        internal static List<string[]> Rows(params string[][] body)
        {
            var rows = new List<string[]> { Header };
            rows.AddRange(body);
            return rows;
        }

        internal static string[][] FourTopics(string heroine = "")
        {
            return new[]
            {
                C("Choice", heroine.Length > 0 ? "TopicChoice," + heroine : "TopicChoice"),
                O("映画の話", "Entertainment"),
                O("事件の話", "Incident"),
                O("選挙の話", "Politics"),
                O("スマホの話", "Technology"),
                C("EndChoice"),
            };
        }

        static ScenarioScript Parse(out List<string> errors, params string[][] body)
        {
            errors = new List<string>();
            return ScenarioScript.Parse(Rows(body), errors);
        }

        [Test]
        public void 話題と相手を読む()
        {
            var script = Parse(out var errors, FourTopics("Najimi"));
            Assert.IsEmpty(errors);
            var choice = (ChoiceNode)script.Nodes[0];
            Assert.AreEqual(ChoiceKind.TopicChoice, choice.Kind);
            Assert.AreEqual(HeroineId.Najimi, choice.Heroine);
            CollectionAssert.AreEqual(
                new ParameterId?[] { ParameterId.Entertainment, ParameterId.Incident, ParameterId.Politics, ParameterId.Technology },
                choice.Options.Select(o => o.Topic));
        }

        [Test]
        public void 四つそろっていないとエラー()
        {
            Parse(out var errors, C("Choice", "TopicChoice"), O("a", "Entertainment"), O("b", "Incident"), O("c", "Incident"), C("EndChoice"));
            Assert.That(errors, Has.Some.Contains("話題 Incident が2つあります"));
            Assert.That(errors, Has.Some.Contains("足りない話題: Politics, Technology"));
        }

        [Test]
        public void 書き間違いはエラー()
        {
            Parse(out var errors,
                C("Choice", "TopicChoice,Zero"), O("a", "Kindness"), O("b"), O("c", "Politics"), O("d", "Technology"), C("EndChoice"),
                C("Choice", "PickableChoice,Najimi"), O("e", "Entertainment"), C("EndChoice"));
            Assert.That(errors, Has.Some.Contains("相手「Zero」はいません"));
            Assert.That(errors, Has.Some.Contains("話題「Kindness」はありません"));
            Assert.That(errors, Has.Some.Contains("中身に話題を書いてください"));
            Assert.That(errors, Has.Some.Contains("PickableChoice の中身には種類だけを書いてください"));
            Assert.That(errors, Has.Some.Contains("Option の命令の中身「Entertainment」は今は書けません"));
        }

        [Test]
        public void Optionの下に行は書けない()
        {
            Parse(out var errors, C("Choice", "TopicChoice"), O("a", "Entertainment"), L("映画いいよね"),
                O("b", "Incident"), O("c", "Politics"), O("d", "Technology"), C("EndChoice"));
            Assert.That(errors, Has.Some.Contains("TopicChoice の Option の下には行を書けません"));
        }
    }

    public class TopicSelectorTests
    {
        static readonly DateTime Sat = new DateTime(2025, 4, 12);
        static readonly string[] Header = { "シナリオID", "話題", "相手", "必要な終了済み", "確率", "優先度", "終わったら", "メモ" };

        static EventTable Table(out List<string> errors, params string[][] body)
        {
            var rows = new List<string[]> { Header };
            rows.AddRange(body);
            errors = new List<string>();
            return EventTable.ParseTopics(rows, errors);
        }

        static EventTable TableOk(params string[][] body)
        {
            var t = Table(out var errors, body);
            Assert.IsEmpty(errors);
            return t;
        }

        static ChoiceNode Choice(string heroine = "Najimi")
        {
            var errors = new List<string>();
            var script = ScenarioScript.Parse(TopicChoiceScriptTests.Rows(TopicChoiceScriptTests.FourTopics(heroine)), errors);
            Assert.IsEmpty(errors);
            return (ChoiceNode)script.Nodes[0];
        }

        static EventContext Ctx => new EventContext { Date = Sat, IsHoliday = true };

        [Test]
        public void 話題シートを読み_書き出すと読み直せる()
        {
            var t = TableOk(
                new[] { "TopicNajimi_Ent_01", "Entertainment", "Najimi", "", "", "", "", "メモ" },
                new[] { "Najimi_06", "Incident", "Najimi", "Najimi_05", "50%", "10", "End", "" },
                new[] { "TopicAny_Tec_01", "Technology", "", "", "", "", "Return", "" });
            Assert.IsTrue(t.IsTopicTable);
            var ev = t.Events[1];
            Assert.AreEqual(ParameterId.Incident, ev.Topic);
            Assert.AreEqual(HeroineId.Najimi, ev.Heroine);
            Assert.AreEqual(50, ev.Probability);
            Assert.AreEqual(10, ev.Priority);
            Assert.IsTrue(ev.EndsAfter);
            Assert.IsNull(t.Events[2].Heroine);
            Assert.IsFalse(t.Events[2].EndsAfter);

            var rows = t.ToRows();
            Assert.AreEqual("話題", rows[0][1]);
            var again = EventTable.ParseTopics(rows, new List<string>());
            CollectionAssert.AreEqual(rows[2], again.ToRows()[2]);
        }

        [Test]
        public void 話題シートの書き間違いはエラー()
        {
            Table(out var errors,
                new[] { "A_01", "Kindness", "", "", "", "", "", "" },
                new[] { "B_01", "Incident", "Zero", "", "", "", "Stop", "" });
            Assert.That(errors, Has.Some.Contains("2行目: 話題「Kindness」はありません"));
            Assert.That(errors, Has.Some.Contains("3行目: 相手「Zero」はいません"));
            Assert.That(errors, Has.Some.Contains("3行目: 終わったら「Stop」は使えません"));

            // イベント表には「話題」「終わったら」の列は書けない. 話題シートには「タイミング」の列は書けない.
            var eventErrors = new List<string>();
            EventTable.Parse(new List<string[]> { new[] { "シナリオID", "タイミング", "話題" } }, eventErrors);
            Assert.That(eventErrors, Has.Some.Contains("「話題」という列は使えません"));
            Table(out errors);
            var topicErrors = new List<string>();
            EventTable.ParseTopics(new List<string[]> { new[] { "シナリオID", "話題", "タイミング" } }, topicErrors);
            Assert.That(topicErrors, Has.Some.Contains("「タイミング」という列は使えません"));
        }

        [Test]
        public void 話題は話題パラメータの確率で選ぶ()
        {
            var choice = Choice();
            var state = new GameState();
            state.SetParameter(ParameterId.Entertainment, 70);
            state.SetParameter(ParameterId.Incident, 30);
            state.SetParameter(ParameterId.Politics, 0);
            state.SetParameter(ParameterId.Technology, 0);
            CollectionAssert.AreEqual(new[] { 70f, 30f, 0f, 0f }, TopicSelector.Percentages(choice, state));

            var counts = new int[4];
            for (int seed = 0; seed < 1000; seed++) counts[TopicSelector.PickTopic(choice, state, new Random(seed))]++;
            Assert.AreEqual(0, counts[2]);
            Assert.AreEqual(0, counts[3]);
            Assert.That(counts[0], Is.InRange(620, 780));

            // すべて0なら同じ確率.
            var zero = new GameState();
            foreach (var p in new[] { ParameterId.Entertainment, ParameterId.Incident, ParameterId.Politics, ParameterId.Technology })
                zero.SetParameter(p, 0);
            CollectionAssert.AreEqual(new[] { 25f, 25f, 25f, 25f }, TopicSelector.Percentages(choice, zero));
        }

        [Test]
        public void 相手が同じか空の行から選ぶ()
        {
            var t = TableOk(
                new[] { "TopicRei_Ent_01", "Entertainment", "Rei", "", "", "", "", "" },
                new[] { "TopicAny_Ent_01", "Entertainment", "", "", "", "", "", "" });
            var state = new GameState();
            for (int seed = 0; seed < 20; seed++)
            {
                var ev = TopicSelector.SelectScenario(t, state, ParameterId.Entertainment, HeroineId.Najimi, Ctx, new Random(seed));
                Assert.AreEqual("TopicAny_Ent_01", ev.ScenarioId);
            }
            Assert.IsNull(TopicSelector.SelectScenario(t, state, ParameterId.Incident, HeroineId.Najimi, Ctx, new Random(0)));
        }

        [Test]
        public void 優先度の大きいものが条件を満たせば必ず選ぶ()
        {
            var t = TableOk(
                new[] { "TopicNajimi_Inc_01", "Incident", "Najimi", "", "", "", "", "" },
                new[] { "Najimi_06", "Incident", "Najimi", "Najimi_05", "", "10", "End", "" });
            var state = new GameState();
            Assert.AreEqual("TopicNajimi_Inc_01", TopicSelector.SelectScenario(t, state, ParameterId.Incident, HeroineId.Najimi, Ctx, new Random(0)).ScenarioId);
            state.MarkScenarioFinished("Najimi_05");
            for (int seed = 0; seed < 10; seed++)
                Assert.AreEqual("Najimi_06", TopicSelector.SelectScenario(t, state, ParameterId.Incident, HeroineId.Najimi, Ctx, new Random(seed)).ScenarioId);
        }

        [Test]
        public void 前回と同じものはほかがあれば選ばず_確率は重み()
        {
            var t = TableOk(
                new[] { "TopicNajimi_Ent_01", "Entertainment", "Najimi", "", "", "", "", "" },
                new[] { "TopicNajimi_Ent_02", "Entertainment", "Najimi", "", "", "", "", "" },
                new[] { "TopicNajimi_Ent_03", "Entertainment", "Najimi", "", "0", "", "", "" });
            var state = new GameState();
            string last = null;
            for (int i = 0; i < 20; i++)
            {
                var id = TopicSelector.SelectScenario(t, state, ParameterId.Entertainment, HeroineId.Najimi, Ctx, new Random(i)).ScenarioId;
                Assert.AreNotEqual("TopicNajimi_Ent_03", id);
                Assert.AreNotEqual(last, id);
                last = id;
            }
            Assert.AreEqual(last, state.GetLastTopicScenario(HeroineId.Najimi, ParameterId.Entertainment));

            // 候補が1つなら、前回と同じでも選ぶ.
            var single = TableOk(new[] { "TopicNajimi_Pol_01", "Politics", "Najimi", "", "", "", "", "" });
            Assert.IsNotNull(TopicSelector.SelectScenario(single, state, ParameterId.Politics, HeroineId.Najimi, Ctx, new Random(0)));
            Assert.IsNotNull(TopicSelector.SelectScenario(single, state, ParameterId.Politics, HeroineId.Najimi, Ctx, new Random(1)));
        }

        [Test]
        public void 最後に呼んだものはセーブデータに残る()
        {
            var state = new GameState();
            state.SetLastTopicScenario(HeroineId.Najimi, ParameterId.Incident, "TopicNajimi_Inc_01");
            state.SetLastTopicScenario(null, ParameterId.Technology, "TopicAny_Tec_01");
            var loaded = GameState.FromSaveData(state.ToSaveData());
            Assert.AreEqual("TopicNajimi_Inc_01", loaded.GetLastTopicScenario(HeroineId.Najimi, ParameterId.Incident));
            Assert.AreEqual("TopicAny_Tec_01", loaded.GetLastTopicScenario(null, ParameterId.Technology));
            Assert.IsNull(GameState.FromSaveData(new SaveData()).GetLastTopicScenario(HeroineId.Najimi, ParameterId.Incident));
        }

        [Test]
        public void 書き出しのときに話題ごとの候補があるか確かめる()
        {
            var errors = new List<string>();
            var script = ScenarioScript.Parse(TopicChoiceScriptTests.Rows(TopicChoiceScriptTests.FourTopics("Najimi")), errors);
            var t = TableOk(
                new[] { "A_01", "Entertainment", "Najimi", "", "", "", "", "" },
                new[] { "B_01", "Incident", "", "", "", "", "", "" },
                new[] { "C_01", "Politics", "Rei", "", "", "", "", "" });
            TopicSelector.CheckCoverage("Date_Najimi_01", script, t, errors);
            Assert.AreEqual(2, errors.Count);
            Assert.That(errors, Has.Some.Contains("Date_Najimi_01 2行目: TopicChoice の話題 Politics で呼べるシナリオ"));
            Assert.That(errors, Has.Some.Contains("話題 Technology"));
        }
    }
}
