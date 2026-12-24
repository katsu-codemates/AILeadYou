using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;
using AILeadYou.Csv;

namespace AILeadYou.GameData
{
    /// <summary>選択肢の選び方の種類.</summary>
    public enum ChoiceKind
    {
        /// <summary>プレイヤーが自由に選ぶ.</summary>
        PickableChoice,
        /// <summary>話題パラメータを参照する(選ばれ方はこれから作る. 今は PickableChoice と同じ).</summary>
        TopicChoice,
        /// <summary>人間パラメータを参照する(選ばれ方はこれから作る. 今は PickableChoice と同じ).</summary>
        PersonalChoice,
    }

    /// <summary>シナリオの行の中身(セリフ行・選択肢・条件分岐).</summary>
    public abstract class ScenarioNode
    {
        /// <summary>Excelの行番号(1始まり. エラー表示用).</summary>
        public int Row;
    }

    /// <summary>
    /// 1行分. セリフ(場所〜BGMの9列)と、その行の効果(Flag/Unflag/Param)・流れ(Next/End)を持つ.
    /// 効果だけの行は HasLine が false.
    /// </summary>
    public class LineNode : ScenarioNode
    {
        /// <summary>場所〜BGMの9列(足りない列は空).</summary>
        public string[] Cells;
        public bool HasLine;

        public readonly List<string> FlagsToSet = new List<string>();
        public readonly List<string> FlagsToClear = new List<string>();
        public readonly List<ParameterChange> ParameterChanges = new List<ParameterChange>();

        /// <summary>この行のあとに移るシナリオ(Next). なければ null.</summary>
        public string NextScenarioId;
        /// <summary>この行でシナリオを終える(End).</summary>
        public bool EndsScenario;
    }

    /// <summary>Choice〜EndChoice.</summary>
    public class ChoiceNode : ScenarioNode
    {
        public ChoiceKind Kind;
        /// <summary>問いかけのセリフ(Choiceの行). 何も書いていなければ HasLine が false.</summary>
        public LineNode Question;
        public readonly List<ChoiceOption> Options = new List<ChoiceOption>();
    }

    /// <summary>選択肢1つ分(Option〜次のOption/EndChoice).</summary>
    public class ChoiceOption
    {
        public int Row;
        /// <summary>ボタンに出す文字.</summary>
        public string Text;
        public readonly List<ScenarioNode> Body = new List<ScenarioNode>();
    }

    /// <summary>If〜(Else〜)EndIf.</summary>
    public class IfNode : ScenarioNode
    {
        public readonly List<ScenarioCondition> Conditions = new List<ScenarioCondition>();
        public readonly List<ScenarioNode> Then = new List<ScenarioNode>();
        public readonly List<ScenarioNode> Else = new List<ScenarioNode>();

        /// <summary>すべての条件を満たすか.</summary>
        public bool Matches(GameState state) => ScenarioCondition.All(Conditions, state);
    }

    /// <summary>
    /// 条件1つ(シナリオの If、デートの会話の「条件」列):
    /// フラグ / !フラグ / パラメータの比較 / 終了済みのシナリオID / !シナリオID.
    /// </summary>
    public class ScenarioCondition
    {
        /// <summary>フラグの条件ならフラグ名.</summary>
        public string Flag;
        /// <summary>終了済みシナリオの条件ならシナリオID.</summary>
        public string FinishedScenario;
        /// <summary>true なら「フラグが立っていない」「まだ終わっていない」.</summary>
        public bool Negated;
        public ParameterCondition Parameter;

        public bool Matches(GameState state)
        {
            if (Parameter != null) return Parameter.Matches(state);
            if (FinishedScenario != null) return state.IsScenarioFinished(FinishedScenario) != Negated;
            return state.HasFlag(Flag) != Negated;
        }

        public override string ToString() => Parameter != null ? Parameter.ToString() : (Negated ? "!" : "") + (FinishedScenario ?? Flag);

        /// <summary>すべての条件を満たすか(空なら true).</summary>
        public static bool All(IEnumerable<ScenarioCondition> conditions, GameState state) => conditions.All(c => c.Matches(state));

        static readonly Regex ComparePattern = new Regex(@"^([A-Za-z][A-Za-z0-9]*)\s*(>=|<=|==|>|<)\s*(-?\d+(?:\.\d+)?)$");

        /// <summary>
        /// 「,」区切りの条件を読む. 書き間違いは error に理由を渡す.
        /// 「名前_2桁の番号」の形はシナリオID(終了済みか)、それ以外はフラグ名として読む.
        /// knownScenarioIds / flagList を渡すと、そこにあるかも確かめる.
        /// </summary>
        public static List<ScenarioCondition> ParseList(string text, Action<string> error,
            ICollection<string> knownScenarioIds = null, FlagList flagList = null)
        {
            var list = new List<ScenarioCondition>();
            foreach (var item in EventTable.SplitList(text))
            {
                var m = ComparePattern.Match(item);
                if (m.Success)
                {
                    if (!ParameterIds.TryParse(m.Groups[1].Value, out var id))
                    {
                        error($"パラメータ「{m.Groups[1].Value}」はありません(使える名前: {ParameterIds.NameList})");
                        continue;
                    }
                    list.Add(new ScenarioCondition
                    {
                        Parameter = new ParameterCondition
                        {
                            Parameter = id,
                            Operator = m.Groups[2].Value,
                            Value = float.Parse(m.Groups[3].Value, CultureInfo.InvariantCulture),
                        },
                    });
                    continue;
                }

                bool negated = item.StartsWith("!") || item.StartsWith("！");
                string name = negated ? item.Substring(1).Trim() : item;

                if (ScenarioId.IsValid(name))
                {
                    if (knownScenarioIds != null && !knownScenarioIds.Contains(name))
                    {
                        error($"シナリオ「{name}」がありません");
                        continue;
                    }
                    list.Add(new ScenarioCondition { FinishedScenario = name, Negated = negated });
                    continue;
                }

                var flagError = FlagName.GetError(name);
                if (flagError != null)
                {
                    error(flagError);
                    continue;
                }
                if (flagList != null && !flagList.Contains(name))
                {
                    error($"フラグ「{name}」はフラグ一覧(ゲームデータ.xlsx の「フラグ」シート)にありません");
                    continue;
                }
                list.Add(new ScenarioCondition { Flag = name, Negated = negated });
            }
            return list;
        }
    }

    /// <summary>パラメータの変化(Param): +5 / -3 / =10.</summary>
    public class ParameterChange
    {
        public ParameterId Parameter;
        /// <summary>'+' '-' '='.</summary>
        public char Operator;
        public float Value;

        public void Apply(GameState state)
        {
            float current = state.GetParameter(Parameter);
            float target = Operator == '+' ? current + Value : Operator == '-' ? current - Value : Value;
            state.ChangeParameter(Parameter, target);
        }

        public override string ToString() => $"{Parameter}{Operator}{Value.ToString(CultureInfo.InvariantCulture)}";
    }

    /// <summary>
    /// シナリオのシート(CSV)を、命令(「命令」「命令の中身」の列)を読み取って木の形にしたもの.
    /// 書き方は ScenarioData の命令一覧を参照. 再生は ScenarioRunner が行う.
    /// </summary>
    public class ScenarioScript
    {
        // 列の並び(1行目は見出し). 場所〜BGMの9列のあとに命令の2列.
        public const int ColPlace = 0;
        public const int ColName = 1;
        public const int ColTalk = 2;
        public const int ColLeft = 3;
        public const int ColCenter = 4;
        public const int ColRight = 5;
        public const int ColEffect = 6;
        public const int ColSoundEffect = 7;
        public const int ColBGM = 8;
        public const int LineColumnCount = 9;
        public const int ColCommand = 9;
        public const int ColArgument = 10;

        /// <summary>選択肢の行に使っていた昔のキャラ番号(今はChoiceを使う).</summary>
        public const string LegacyChoiceName = "30";

        public readonly List<ScenarioNode> Nodes = new List<ScenarioNode>();

        static readonly Regex ParamChangePattern = new Regex(@"^([A-Za-z][A-Za-z0-9]*)\s*([+\-=])\s*(\d+(?:\.\d+)?)$");

        static readonly string[] Commands = { "Choice", "Option", "EndChoice", "If", "Else", "EndIf", "Flag", "Unflag", "Param", "Next", "End" };

        /// <summary>使える命令の一覧(エラー表示用).</summary>
        public static string CommandList => string.Join(", ", Commands);

        /// <summary>
        /// シートの行(1行目は見出し)を読む. 書き間違いは errors に「n行目: 理由」で足す.
        /// knownScenarioIds / flagList を渡すと、Nextのシナリオやフラグ名がそこにあるかも確かめる.
        /// </summary>
        public static ScenarioScript Parse(IList<string[]> rows, List<string> errors,
            ICollection<string> knownScenarioIds = null, FlagList flagList = null)
        {
            var script = new ScenarioScript();
            var parser = new Parser(errors, knownScenarioIds, flagList);
            parser.Run(rows, script.Nodes);
            return script;
        }

        /// <summary>全部の行(入れ子の中も含む)を上から順にたどる.</summary>
        public IEnumerable<ScenarioNode> AllNodes() => Walk(Nodes);

        static IEnumerable<ScenarioNode> Walk(IEnumerable<ScenarioNode> nodes)
        {
            foreach (var node in nodes)
            {
                yield return node;
                IEnumerable<ScenarioNode> children = null;
                switch (node)
                {
                    case ChoiceNode c:
                        children = new ScenarioNode[] { c.Question }.Concat(c.Options.SelectMany(o => o.Body));
                        break;
                    case IfNode i:
                        children = i.Then.Concat(i.Else);
                        break;
                }
                if (children == null) continue;
                foreach (var child in Walk(children)) yield return child;
            }
        }

        // ------------------------------------------------------------------
        // 読み取り
        // ------------------------------------------------------------------

        class Parser
        {
            readonly List<string> errors;
            readonly ICollection<string> knownScenarioIds;
            readonly FlagList flagList;

            // 開いているブロック(Choice / If). 一番上が今のブロック.
            class Block
            {
                public int Row;
                public ChoiceNode Choice;
                public IfNode If;
                public bool InElse;
                /// <summary>今行を足す先.</summary>
                public List<ScenarioNode> Target;
            }

            readonly Stack<Block> blocks = new Stack<Block>();

            public Parser(List<string> errors, ICollection<string> knownScenarioIds, FlagList flagList)
            {
                this.errors = errors;
                this.knownScenarioIds = knownScenarioIds;
                this.flagList = flagList;
            }

            void Error(int row, string message) => errors.Add($"{row}行目: {message}");

            public void Run(IList<string[]> rows, List<ScenarioNode> root)
            {
                // 1行目は見出しなので飛ばす. 行番号はExcelと同じ1始まり.
                for (int i = 1; i < rows.Count; i++)
                {
                    var row = rows[i];
                    if (CsvParser.IsEmptyRow(row)) continue;
                    ReadRow(i + 1, row, root);
                }

                foreach (var block in blocks)
                {
                    if (block.Choice != null) Error(block.Row, "Choice に対応する EndChoice がありません");
                    else Error(block.Row, "If に対応する EndIf がありません");
                }
            }

            List<ScenarioNode> Target(List<ScenarioNode> root) => blocks.Count > 0 ? blocks.Peek().Target : root;

            void ReadRow(int rowNumber, string[] row, List<ScenarioNode> root)
            {
                string Cell(int c) => c < row.Length && row[c] != null ? row[c].Trim() : "";

                var cells = new string[LineColumnCount];
                for (int c = 0; c < LineColumnCount; c++) cells[c] = c < row.Length && row[c] != null ? row[c] : "";
                bool hasLine = cells.Any(s => s.Trim().Length > 0);

                string command = Cell(ColCommand);
                string argument = Cell(ColArgument);

                if (Cell(ColName) == LegacyChoiceName)
                {
                    Error(rowNumber, $"キャラ列の {LegacyChoiceName}(選択肢)は使えなくなりました。命令の列に Choice / Option / EndChoice を書いてください");
                    return;
                }

                // Choice の直後は Option しか書けない(どの選択肢の中身か分からないため).
                if (blocks.Count > 0 && blocks.Peek().Choice != null && blocks.Peek().Target == null
                    && command != "Option" && command != "EndChoice")
                {
                    Error(rowNumber, "Choice のすぐ下には Option を書いてください");
                    return;
                }

                switch (command)
                {
                    case "":
                    case "Flag":
                    case "Unflag":
                    case "Param":
                    case "Next":
                    case "End":
                        ReadLine(rowNumber, cells, hasLine, command, argument, root);
                        return;

                    case "Choice":
                    {
                        var choice = new ChoiceNode { Row = rowNumber, Kind = ParseChoiceKind(rowNumber, argument) };
                        choice.Question = new LineNode { Row = rowNumber, Cells = cells, HasLine = hasLine };
                        Target(root).Add(choice);
                        blocks.Push(new Block { Row = rowNumber, Choice = choice, Target = null });
                        return;
                    }

                    case "Option":
                    {
                        if (blocks.Count == 0 || blocks.Peek().Choice == null)
                        {
                            Error(rowNumber, "Option が Choice〜EndChoice の外にあります");
                            return;
                        }
                        string text = cells[ColTalk].Trim();
                        if (text.Length == 0) Error(rowNumber, "Option の内容(ボタンに出す文字)が空です");
                        if (OnlyTalk(cells) == false) Error(rowNumber, "Option の行には内容(ボタンに出す文字)だけを書いてください");
                        if (argument.Length > 0) Error(rowNumber, $"Option の命令の中身「{argument}」は今は書けません(別のシナリオへ移るときは中身の行に Next を書いてください)");
                        var option = new ChoiceOption { Row = rowNumber, Text = cells[ColTalk] };
                        var block = blocks.Peek();
                        block.Choice.Options.Add(option);
                        block.Target = option.Body;
                        return;
                    }

                    case "EndChoice":
                    {
                        NoLineNoArgument(rowNumber, command, hasLine, argument);
                        if (blocks.Count == 0 || blocks.Peek().Choice == null)
                        {
                            Error(rowNumber, blocks.Count > 0 ? "If の中で EndChoice があります(先に EndIf で閉じてください)" : "EndChoice に対応する Choice がありません");
                            return;
                        }
                        var block = blocks.Pop();
                        if (block.Choice.Options.Count == 0) Error(block.Row, "Choice に Option が1つもありません");
                        return;
                    }

                    case "If":
                    {
                        if (hasLine) Error(rowNumber, "If の行には命令だけを書いてください(セリフは次の行に)");
                        var node = new IfNode { Row = rowNumber };
                        ParseConditions(rowNumber, argument, node.Conditions);
                        Target(root).Add(node);
                        blocks.Push(new Block { Row = rowNumber, If = node, Target = node.Then });
                        return;
                    }

                    case "Else":
                    {
                        NoLineNoArgument(rowNumber, command, hasLine, argument);
                        if (blocks.Count == 0 || blocks.Peek().If == null)
                        {
                            Error(rowNumber, blocks.Count > 0 ? "選択肢の中で Else があります(先に EndChoice で閉じてください)" : "Else に対応する If がありません");
                            return;
                        }
                        var block = blocks.Peek();
                        if (block.InElse) Error(rowNumber, "1つの If に Else が2つあります");
                        block.InElse = true;
                        block.Target = block.If.Else;
                        return;
                    }

                    case "EndIf":
                    {
                        NoLineNoArgument(rowNumber, command, hasLine, argument);
                        if (blocks.Count == 0 || blocks.Peek().If == null)
                        {
                            Error(rowNumber, blocks.Count > 0 ? "選択肢の中で EndIf があります(先に EndChoice で閉じてください)" : "EndIf に対応する If がありません");
                            return;
                        }
                        blocks.Pop();
                        return;
                    }

                    default:
                        Error(rowNumber, $"命令「{command}」はありません(使える命令: {CommandList})");
                        return;
                }
            }

            void ReadLine(int rowNumber, string[] cells, bool hasLine, string command, string argument, List<ScenarioNode> root)
            {
                var line = new LineNode { Row = rowNumber, Cells = cells, HasLine = hasLine };
                switch (command)
                {
                    case "Flag":
                        ParseFlags(rowNumber, command, argument, line.FlagsToSet);
                        break;
                    case "Unflag":
                        ParseFlags(rowNumber, command, argument, line.FlagsToClear);
                        break;
                    case "Param":
                        ParseParameterChanges(rowNumber, argument, line.ParameterChanges);
                        break;
                    case "Next":
                    {
                        var idError = ScenarioId.GetError(argument);
                        if (argument.Length == 0) Error(rowNumber, "Next の命令の中身に、移る先のシナリオIDを書いてください");
                        else if (idError != null) Error(rowNumber, $"Next: {idError}");
                        else if (knownScenarioIds != null && !knownScenarioIds.Contains(argument)) Error(rowNumber, $"Next: シナリオ「{argument}」がありません");
                        line.NextScenarioId = argument;
                        break;
                    }
                    case "End":
                        if (argument.Length > 0) Error(rowNumber, "End の命令の中身には何も書かないでください");
                        line.EndsScenario = true;
                        break;
                    default:
                        if (argument.Length > 0) Error(rowNumber, "命令がないのに命令の中身が書いてあります");
                        break;
                }
                Target(root).Add(line);
            }

            void NoLineNoArgument(int rowNumber, string command, bool hasLine, string argument)
            {
                if (hasLine) Error(rowNumber, $"{command} の行には命令だけを書いてください");
                if (argument.Length > 0) Error(rowNumber, $"{command} の命令の中身には何も書かないでください");
            }

            static bool OnlyTalk(string[] cells)
            {
                for (int c = 0; c < cells.Length; c++)
                {
                    if (c != ColTalk && cells[c].Trim().Length > 0) return false;
                }
                return true;
            }

            ChoiceKind ParseChoiceKind(int rowNumber, string argument)
            {
                if (argument.Length == 0) return ChoiceKind.PickableChoice;
                foreach (ChoiceKind kind in Enum.GetValues(typeof(ChoiceKind)))
                {
                    if (string.Equals(kind.ToString(), argument, StringComparison.Ordinal)) return kind;
                }
                Error(rowNumber, $"選択肢の種類「{argument}」はありません(使える種類: {string.Join(", ", Enum.GetNames(typeof(ChoiceKind)))})");
                return ChoiceKind.PickableChoice;
            }

            void ParseFlags(int rowNumber, string command, string argument, List<string> into)
            {
                var names = EventTable.SplitList(argument).ToList();
                if (names.Count == 0) Error(rowNumber, $"{command} の命令の中身にフラグ名を書いてください");
                foreach (var name in names)
                {
                    if (CheckFlag(rowNumber, command, name)) into.Add(name);
                }
            }

            bool CheckFlag(int rowNumber, string context, string name)
            {
                var error = FlagName.GetError(name);
                if (error != null)
                {
                    Error(rowNumber, $"{context}: {error}");
                    return false;
                }
                if (flagList != null && !flagList.Contains(name))
                {
                    Error(rowNumber, $"{context}: フラグ「{name}」はフラグ一覧(ゲームデータ.xlsx の「フラグ」シート)にありません");
                    return false;
                }
                return true;
            }

            void ParseParameterChanges(int rowNumber, string argument, List<ParameterChange> into)
            {
                var items = EventTable.SplitList(argument).ToList();
                if (items.Count == 0) Error(rowNumber, "Param の命令の中身を書いてください(例 NajimiLovePoint+5)");
                foreach (var item in items)
                {
                    var m = ParamChangePattern.Match(item);
                    if (!m.Success)
                    {
                        Error(rowNumber, $"Param「{item}」は「名前 +/-/= 数」の形になっていません(例 NajimiLovePoint+5, Stress-3, Stress=10)");
                        continue;
                    }
                    if (!ParameterIds.TryParse(m.Groups[1].Value, out var id))
                    {
                        Error(rowNumber, $"Param: パラメータ「{m.Groups[1].Value}」はありません(使える名前: {ParameterIds.NameList})");
                        continue;
                    }
                    into.Add(new ParameterChange
                    {
                        Parameter = id,
                        Operator = m.Groups[2].Value[0],
                        Value = float.Parse(m.Groups[3].Value, CultureInfo.InvariantCulture),
                    });
                }
            }

            void ParseConditions(int rowNumber, string argument, List<ScenarioCondition> into)
            {
                if (EventTable.SplitList(argument).Any() == false)
                    Error(rowNumber, "If の命令の中身に条件を書いてください(例 Najimi_ContactExchanged, !Najimi_ContactExchanged, NajimiLovePoint>=30, Main_01)");
                into.AddRange(ScenarioCondition.ParseList(argument, e => Error(rowNumber, $"If: {e}"), knownScenarioIds, flagList));
            }
        }
    }
}
