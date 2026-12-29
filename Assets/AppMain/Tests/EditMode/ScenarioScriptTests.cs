using System;
using System.Collections.Generic;
using System.Linq;
using AILeadYou.GameData;
using NUnit.Framework;

namespace AILeadYou.Tests
{
    public class ScenarioScriptTests
    {
        static readonly string[] Header = { "場所", "キャラ", "内容", "左", "中央", "右", "演出", "効果音", "BGM", "命令", "命令の中身" };

        /// <summary>セリフ行.</summary>
        static string[] L(string talk, string command = "", string argument = "", string name = "1")
        {
            return new[] { "", name, talk, "", "", "", "", "", "", command, argument };
        }

        /// <summary>命令だけの行.</summary>
        static string[] C(string command, string argument = "")
        {
            return new[] { "", "", "", "", "", "", "", "", "", command, argument };
        }

        /// <summary>選択肢の行.</summary>
        static string[] O(string text)
        {
            return new[] { "", "", text, "", "", "", "", "", "", "Option", "" };
        }

        static List<string[]> Rows(params string[][] body)
        {
            var rows = new List<string[]> { Header };
            rows.AddRange(body);
            return rows;
        }

        static FlagList Flags(params string[] names)
        {
            var rows = new List<string[]> { new[] { "フラグ名", "説明" } };
            rows.AddRange(names.Select(n => new[] { n, "" }));
            return FlagList.Parse(rows, new List<string>());
        }

        static ScenarioScript Parse(List<string[]> rows, out List<string> errors, ICollection<string> ids = null, FlagList flags = null)
        {
            errors = new List<string>();
            return ScenarioScript.Parse(rows, errors, ids, flags);
        }

        static ScenarioScript ParseOk(params string[][] body)
        {
            var script = Parse(Rows(body), out var errors);
            Assert.That(errors, Is.Empty);
            return script;
        }

        /// <summary>選択肢を choices の順に選びながら最後まで進め、見たセリフを返す.</summary>
        static List<string> Play(ScenarioScript script, GameState state, out string next, params int[] choices)
        {
            var runner = new ScenarioRunner(script, state);
            var seen = new List<string>();
            var queue = new Queue<int>(choices);
            for (int guard = 0; guard < 1000; guard++)
            {
                var step = runner.Next();
                switch (step.Kind)
                {
                    case ScenarioStepKind.Line:
                        seen.Add(step.Line.Cells[ScenarioScript.ColTalk]);
                        break;
                    case ScenarioStepKind.Choice:
                        if (step.Line.HasLine) seen.Add(step.Line.Cells[ScenarioScript.ColTalk]);
                        seen.Add("[" + string.Join("/", step.Choice.Options.Select(o => o.Text)) + "]");
                        runner.Choose(queue.Dequeue());
                        break;
                    case ScenarioStepKind.End:
                        next = step.NextScenarioId;
                        return seen;
                }
            }
            throw new Exception("終わりません");
        }

        static List<string> Play(ScenarioScript script, params int[] choices) => Play(script, new GameState(), out _, choices);

        // ------------------------------------------------------------------
        // 普通のセリフ
        // ------------------------------------------------------------------

        [Test]
        public void 命令のないシートは上から順に流れる()
        {
            var script = ParseOk(L("a"), L("b"), L("c"));
            Assert.That(Play(script), Is.EqualTo(new[] { "a", "b", "c" }));
        }

        [Test]
        public void 命令の列がない昔のシートも読める()
        {
            var rows = new List<string[]>
            {
                new[] { "場所", "キャラ", "内容", "左", "中央", "右", "演出", "効果音", "BGM" },
                new[] { "自室", "2", "a", "", "", "2|Crying", "", "", "ポップ" },
                new[] { "", "2", "b" },
            };
            var script = Parse(rows, out var errors);
            Assert.That(errors, Is.Empty);
            Assert.That(Play(script), Is.EqualTo(new[] { "a", "b" }));
            var first = (LineNode)script.Nodes[0];
            Assert.That(first.Cells[ScenarioScript.ColRight], Is.EqualTo("2|Crying"));
            Assert.That(first.Cells[ScenarioScript.ColBGM], Is.EqualTo("ポップ"));
        }

        [Test]
        public void 空の行は飛ばす()
        {
            var script = ParseOk(L("a"), new string[11], L("b"));
            Assert.That(Play(script), Is.EqualTo(new[] { "a", "b" }));
        }

        // ------------------------------------------------------------------
        // 選択肢
        // ------------------------------------------------------------------

        static string[][] WalkHome => new[]
        {
            L("一緒に帰らない？", "Choice", "PickableChoice"),
            O("いいよ"),
            L("やった！", "Param", "NajimiLovePoint+5"),
            O("ごめん"),
            L("そっか…", "Param", "NajimiLovePoint-2"),
            O("寄り道しよう"),
            L("えっ…", "Param", "NajimiLovePoint+10"),
            L("どこ行く？", "Next", "WalkHome_Najimi_02"),
            C("EndChoice"),
            L("合流"),
        };

        [Test]
        public void 選んだ選択肢の中身を流してEndChoiceの下へ合流する()
        {
            var script = ParseOk(WalkHome);
            var state = new GameState();
            var seen = Play(script, state, out var next, 0);
            Assert.That(seen, Is.EqualTo(new[] { "一緒に帰らない？", "[いいよ/ごめん/寄り道しよう]", "やった！", "合流" }));
            Assert.That(next, Is.Null);
            Assert.That(state.GetParameter(ParameterId.NajimiLovePoint), Is.EqualTo(5f));
        }

        [Test]
        public void Nextがあればそのシナリオへ移り合流しない()
        {
            var script = ParseOk(WalkHome);
            var state = new GameState();
            var seen = Play(script, state, out var next, 2);
            Assert.That(seen, Is.EqualTo(new[] { "一緒に帰らない？", "[いいよ/ごめん/寄り道しよう]", "えっ…", "どこ行く？" }));
            Assert.That(next, Is.EqualTo("WalkHome_Najimi_02"));
            Assert.That(state.GetParameter(ParameterId.NajimiLovePoint), Is.EqualTo(10f));
        }

        [Test]
        public void 選択肢の種類を読む()
        {
            var script = ParseOk(C("Choice", "TopicChoice"),
                                 new[] { "", "", "a", "", "", "", "", "", "", "Option", "Entertainment" },
                                 new[] { "", "", "b", "", "", "", "", "", "", "Option", "Incident" },
                                 new[] { "", "", "c", "", "", "", "", "", "", "Option", "Politics" },
                                 new[] { "", "", "d", "", "", "", "", "", "", "Option", "Technology" },
                                 C("EndChoice"),
                                 C("Choice", "PersonalChoice"),
                                 new[] { "", "", "b", "", "", "", "", "", "", "Option", "Appearance" }, C("EndChoice"),
                                 C("Choice"), O("c"), C("EndChoice"));
            var kinds = script.Nodes.Cast<ChoiceNode>().Select(c => c.Kind);
            Assert.That(kinds, Is.EqualTo(new[] { ChoiceKind.TopicChoice, ChoiceKind.PersonalChoice, ChoiceKind.PickableChoice }));
            Assert.That(((ChoiceNode)script.Nodes[2]).Question.HasLine, Is.False);
        }

        [Test]
        public void 中身のない選択肢はそのまま合流する()
        {
            var script = ParseOk(C("Choice"), O("a"), O("b"), L("b1"), C("EndChoice"), L("end"));
            Assert.That(Play(script, 0), Is.EqualTo(new[] { "[a/b]", "end" }));
            Assert.That(Play(script, 1), Is.EqualTo(new[] { "[a/b]", "b1", "end" }));
        }

        [Test]
        public void 選択肢の中に選択肢やIfを入れられる()
        {
            var script = ParseOk(
                C("Choice"), O("a"),
                    C("Choice"), O("a1"), L("a1"), O("a2"), C("EndChoice"),
                    L("a-end"),
                O("b"),
                    C("If", "Stress>=50"), L("tired"), C("Else"), L("fine"), C("EndIf"),
                C("EndChoice"),
                L("end"));
            Assert.That(Play(script, 0, 0), Is.EqualTo(new[] { "[a/b]", "[a1/a2]", "a1", "a-end", "end" }));
            Assert.That(Play(script, 1), Is.EqualTo(new[] { "[a/b]", "fine", "end" }));
        }

        // ------------------------------------------------------------------
        // 条件分岐
        // ------------------------------------------------------------------

        [Test]
        public void Ifはすべての条件を満たすときだけ流す()
        {
            var script = ParseOk(
                C("If", "Najimi_ContactExchanged, NajimiLovePoint>=30"), L("yes"), C("Else"), L("no"), C("EndIf"),
                C("If", "!Najimi_ContactExchanged"), L("not-exchanged"), C("EndIf"),
                L("end"));

            Assert.That(Play(script, new GameState(), out _), Is.EqualTo(new[] { "no", "not-exchanged", "end" }));

            var state = new GameState();
            state.SetFlag("Najimi_ContactExchanged");
            state.SetParameter(ParameterId.NajimiLovePoint, 30);
            Assert.That(Play(script, state, out _), Is.EqualTo(new[] { "yes", "end" }));

            state.SetParameter(ParameterId.NajimiLovePoint, 29);
            Assert.That(Play(script, state, out _), Is.EqualTo(new[] { "no", "end" }));
        }

        // ------------------------------------------------------------------
        // 効果と流れ
        // ------------------------------------------------------------------

        [Test]
        public void FlagとUnflagはその行に来たときに反映する()
        {
            var script = ParseOk(L("a", "Flag", "A_1, B_1"), C("Unflag", "B_1"), C("If", "A_1, !B_1"), L("ok"), C("EndIf"));
            var state = new GameState();
            Assert.That(Play(script, state, out _), Is.EqualTo(new[] { "a", "ok" }));
            Assert.That(state.HasFlag("A_1"), Is.True);
            Assert.That(state.HasFlag("B_1"), Is.False);
        }

        [Test]
        public void Paramは増やす減らす決めるができ上限で止まる()
        {
            var script = ParseOk(C("Param", "Stress+5, Kindness=190, ReiLovePoint-3"), C("Param", "Kindness+50"));
            var state = new GameState();
            state.SetParameter(ParameterId.Stress, 10);
            Play(script, state, out _);
            Assert.That(state.GetParameter(ParameterId.Stress), Is.EqualTo(15f));
            Assert.That(state.GetParameter(ParameterId.Kindness), Is.EqualTo(200f));
            Assert.That(state.GetParameter(ParameterId.ReiLovePoint), Is.EqualTo(0f));
        }

        [Test]
        public void 話題パラメータを変えても合計は100のまま()
        {
            var script = ParseOk(C("Param", "Entertainment+20"));
            var state = new GameState(); // 25ずつ
            Play(script, state, out _);
            Assert.That(state.GetParameter(ParameterId.Entertainment), Is.EqualTo(45f).Within(0.001f));
            Assert.That(state.GetParameter(ParameterId.Incident), Is.EqualTo(55f / 3f).Within(0.001f));
            float sum = ParameterIds.All.Where(ParameterIds.IsTopic).Sum(p => state.GetParameter(p));
            Assert.That(sum, Is.EqualTo(100f).Within(0.001f));
        }

        [Test]
        public void 話題パラメータでほかが0なら残りを3等分する()
        {
            var state = new GameState();
            state.SetParameter(ParameterId.Entertainment, 100);
            state.SetParameter(ParameterId.Incident, 0);
            state.SetParameter(ParameterId.Politics, 0);
            state.SetParameter(ParameterId.Technology, 0);
            state.ChangeParameter(ParameterId.Entertainment, 70);
            Assert.That(state.GetParameter(ParameterId.Politics), Is.EqualTo(10f).Within(0.001f));
        }

        [Test]
        public void Endはその行を見せてから終える()
        {
            var script = ParseOk(L("a"), L("b", "End"), L("c"));
            Assert.That(Play(script, new GameState(), out var next), Is.EqualTo(new[] { "a", "b" }));
            Assert.That(next, Is.Null);
        }

        [Test]
        public void セリフのないNextはすぐ移る()
        {
            var script = ParseOk(C("Choice"), O("a"), C("Next", "Main_02"), O("b"), C("EndChoice"), L("end"));
            Assert.That(Play(script, new GameState(), out var next, 0), Is.EqualTo(new[] { "[a/b]" }));
            Assert.That(next, Is.EqualTo("Main_02"));
        }

        [Test]
        public void 終わったあともEndを返し続ける()
        {
            var runner = new ScenarioRunner(ParseOk(L("a")), new GameState());
            Assert.That(runner.Next().Kind, Is.EqualTo(ScenarioStepKind.Line));
            Assert.That(runner.Next().Kind, Is.EqualTo(ScenarioStepKind.End));
            Assert.That(runner.Next().Kind, Is.EqualTo(ScenarioStepKind.End));
        }

        // ------------------------------------------------------------------
        // 書き間違い
        // ------------------------------------------------------------------

        static List<string> Errors(params string[][] body)
        {
            Parse(Rows(body), out var errors);
            return errors;
        }

        static void AssertError(string expectedPart, params string[][] body)
        {
            var errors = Errors(body);
            Assert.That(errors, Has.Some.Contains(expectedPart), string.Join("\n", errors));
        }

        [Test]
        public void ブロックの対応が取れていなければエラー()
        {
            AssertError("2行目: Choice に対応する EndChoice", C("Choice"), O("a"));
            AssertError("2行目: If に対応する EndIf", C("If", "A_1"), L("a"));
            AssertError("EndChoice に対応する Choice がありません", C("EndChoice"));
            AssertError("Else に対応する If がありません", C("Else"));
            AssertError("EndIf に対応する If がありません", C("EndIf"));
            AssertError("Option が Choice〜EndChoice の外", O("a"));
            AssertError("先に EndIf で閉じて", C("Choice"), O("a"), C("If", "A_1"), C("EndChoice"));
            AssertError("Else が2つ", C("If", "A_1"), C("Else"), C("Else"), C("EndIf"));
        }

        [Test]
        public void Choiceのすぐ下はOptionでなければエラー()
        {
            AssertError("3行目: Choice のすぐ下には Option", C("Choice"), L("a"), O("b"), C("EndChoice"));
            AssertError("2行目: Choice に Option が1つもありません", C("Choice"), C("EndChoice"));
        }

        [Test]
        public void Optionの書き間違いはエラー()
        {
            AssertError("内容(ボタンに出す文字)が空", C("Choice"), O(""), C("EndChoice"));
            AssertError("今は書けません", C("Choice"), new[] { "", "", "a", "", "", "", "", "", "", "Option", "Main_02" }, C("EndChoice"));
            AssertError("内容(ボタンに出す文字)だけ", C("Choice"), new[] { "", "1", "a", "", "", "", "", "", "", "Option", "" }, C("EndChoice"));
        }

        [Test]
        public void 命令や中身の書き間違いはエラー()
        {
            AssertError("命令「Goto」はありません", C("Goto", "A"));
            AssertError("選択肢の種類「Random」はありません", C("Choice", "Random"), O("a"), C("EndChoice"));
            AssertError("Param「Stress+」", C("Param", "Stress+"));
            AssertError("パラメータ「Love」はありません", C("Param", "Love+5"));
            AssertError("パラメータ「Love」はありません", C("If", "Love>=5"), C("EndIf"));
            AssertError("Next の命令の中身に", C("Next"));
            AssertError("Next:", C("Next", "main 2"));
            AssertError("End の命令の中身には何も", C("End", "x"));
            AssertError("命令がないのに", L("a", "", "x"));
            AssertError("If の行には命令だけ", L("a", "If", "A_1"), C("EndIf"));
            AssertError("Flag の命令の中身にフラグ名", C("Flag"));
            AssertError("If の命令の中身に条件", C("If"), C("EndIf"));
        }

        [Test]
        public void キャラ列の30はエラー()
        {
            AssertError("キャラ列の 30", L("はい,いいえ", name: "30"));
        }

        [Test]
        public void シナリオIDとフラグ名は一覧があれば確かめる()
        {
            var rows = Rows(C("Next", "Main_99"), C("Flag", "Typo_Flag"), C("If", "!Typo_Flag"), C("EndIf"), C("Next", "Main_01"), C("Flag", "Known_Flag"));
            Parse(rows, out var errors, new HashSet<string> { "Main_01" }, Flags("Known_Flag"));
            Assert.That(errors.Count, Is.EqualTo(3), string.Join("\n", errors));
            Assert.That(errors[0], Does.Contain("2行目: Next: シナリオ「Main_99」がありません"));
            Assert.That(errors[1], Does.Contain("3行目: Flag: フラグ「Typo_Flag」"));
            Assert.That(errors[2], Does.Contain("4行目: If: フラグ「Typo_Flag」"));
        }

        [Test]
        public void 全部の行をたどれる()
        {
            var script = ParseOk(WalkHome);
            var rows = script.AllNodes().Select(n => n.Row).ToList();
            // EndChoice の行(10行目)は木に残らない.
            Assert.That(rows, Is.EqualTo(new[] { 2, 2, 4, 6, 8, 9, 11 }));
        }
    }
}
