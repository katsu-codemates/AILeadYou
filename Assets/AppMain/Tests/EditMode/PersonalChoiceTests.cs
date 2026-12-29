using System.Collections.Generic;
using System.Linq;
using AILeadYou.GameData;
using NUnit.Framework;

namespace AILeadYou.Tests
{
    public class PersonalChoiceTests
    {
        static string[] Row(string talk, string command, string argument) =>
            new[] { "", "", talk, "", "", "", "", "", "", command, argument };

        /// <summary>Option の中身を順に渡して PersonalChoice を1つ作る(1行目は見出し、2行目が Choice、3行目から Option).</summary>
        static ChoiceNode Choice(out List<string> errors, params string[] arguments)
        {
            var rows = new List<string[]> { new[] { "場所" }, Row("", "Choice", "PersonalChoice") };
            rows.AddRange(arguments.Select((a, i) => Row("選択肢" + i, "Option", a)));
            rows.Add(Row("", "EndChoice", ""));
            errors = new List<string>();
            return (ChoiceNode)ScenarioScript.Parse(rows, errors).Nodes[0];
        }

        static ChoiceNode ChoiceOk(params string[] arguments)
        {
            var choice = Choice(out var errors, arguments);
            Assert.That(errors, Is.Empty);
            return choice;
        }

        static void AssertOneError(string expected, params string[] arguments)
        {
            Choice(out var errors, arguments);
            Assert.That(errors, Has.Count.EqualTo(1));
            Assert.That(errors[0], Does.Contain(expected));
        }

        static GameState State(params (ParameterId id, float value)[] values)
        {
            var state = new GameState();
            foreach (var id in ParameterIds.All.Where(ParameterIds.IsPersonal)) state.SetParameter(id, 0);
            foreach (var (id, value) in values) state.SetParameter(id, value);
            return state;
        }

        [Test]
        public void 比較条件は値がいちばん大きいものを選ぶ()
        {
            var choice = ChoiceOk("Appearance", "Toughness", "Kindness", "Intelligence");
            Assert.That(PersonalSelector.Pick(choice, State((ParameterId.Appearance, 40), (ParameterId.Kindness, 60), (ParameterId.Toughness, 50))), Is.EqualTo(2));
            // 選択肢にないステータスは見ない.
            Assert.That(PersonalSelector.Pick(choice, State((ParameterId.Intelligence, 1), (ParameterId.Stress, 200))), Is.EqualTo(3));
        }

        [Test]
        public void 比較条件で同点なら上の行を選ぶ()
        {
            var state = State((ParameterId.Appearance, 70), (ParameterId.Toughness, 70), (ParameterId.Kindness, 10));
            Assert.That(PersonalSelector.Pick(ChoiceOk("Kindness", "Toughness", "Appearance"), state), Is.EqualTo(1));
            Assert.That(PersonalSelector.Pick(ChoiceOk("Appearance", "Kindness", "Toughness"), state), Is.EqualTo(0));
        }

        [Test]
        public void 上限条件はちょうどの値から満たす()
        {
            var choice = ChoiceOk("Toughness>=50", "");
            Assert.That(PersonalSelector.Pick(choice, State((ParameterId.Toughness, 50))), Is.EqualTo(0));
            Assert.That(PersonalSelector.Pick(choice, State((ParameterId.Toughness, 49.9f))), Is.EqualTo(1));
        }

        [Test]
        public void 上限条件を複数満たしたら値に関係なく上の行を選ぶ()
        {
            var choice = ChoiceOk("", "Kindness >= 30", "Toughness>=50");
            Assert.That(PersonalSelector.Pick(choice, State((ParameterId.Kindness, 30), (ParameterId.Toughness, 200))), Is.EqualTo(1));
            Assert.That(PersonalSelector.Pick(choice, State((ParameterId.Toughness, 200))), Is.EqualTo(2));
            // 空の Option はどこに書いてもよい.
            Assert.That(PersonalSelector.Pick(choice, State()), Is.EqualTo(0));
        }

        [Test]
        public void 六つのステータスはどちらの条件でも使える()
        {
            foreach (var id in new[] { ParameterId.Appearance, ParameterId.Toughness, ParameterId.Kindness,
                                       ParameterId.Intelligence, ParameterId.Stress, ParameterId.Addiction })
            {
                var other = id == ParameterId.Appearance ? "Toughness" : "Appearance";
                Assert.That(PersonalSelector.Pick(ChoiceOk(other, id.ToString()), State((id, 10))), Is.EqualTo(1));
                Assert.That(PersonalSelector.Pick(ChoiceOk("", id + ">=10"), State((id, 10))), Is.EqualTo(1));
            }
        }

        [Test]
        public void ボタンに出すステータス()
        {
            var state = State((ParameterId.Toughness, 49.6f), (ParameterId.Addiction, 120));
            Assert.That(PersonalSelector.StatusText(ChoiceOk("Toughness").Options[0], state), Is.EqualTo("度胸 49"));
            var options = ChoiceOk("Toughness>=50", "Addiction>=100", "").Options;
            Assert.That(options.Select(o => PersonalSelector.StatusText(o, state)), Is.EqualTo(new[] { "度胸 49/50", "スマホ依存度 120/100", "" }));
        }

        [Test]
        public void 書き間違いはエラーになる()
        {
            AssertOneError("2行目: PersonalChoice に比較条件", "Appearance", "Toughness>=50", "");
            AssertOneError("命令の中身が空の Option を1つ", "Toughness>=50");
            AssertOneError("4行目: 命令の中身が空の Option は1つだけ", "", "", "Toughness>=50");
            AssertOneError("比較条件(例 Appearance)か上限条件", "", "");
            AssertOneError("4行目: 比較条件の PersonalChoice では", "Appearance", "");
            AssertOneError("4行目: 比較条件 Appearance が2つ", "Appearance", "Appearance");
            AssertOneError("は満たせません", "Toughness>=201", "");
            foreach (var bad in new[] { "Charm", "Entertainment", "NajimiLovePoint>=10", "Toughness<50", "Toughness>=", "Toughness>=50,Kindness>=50" })
                AssertOneError($"3行目: PersonalChoice の Option の命令の中身「{bad}」は読めません", bad, "");
        }

        [Test]
        public void 上の行に隠れて選ばれない上限条件はエラーになる()
        {
            ChoiceOk("Toughness>=80", "Toughness>=50", "");
            AssertOneError("4行目: 上限条件 Toughness>=80", "Toughness>=50", "Toughness>=80", "");
            AssertOneError("4行目: 上限条件 Toughness>=50", "Toughness>=50", "Toughness>=50", "");
        }
    }
}
