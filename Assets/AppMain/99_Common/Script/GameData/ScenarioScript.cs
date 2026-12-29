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
        /// <summary>
        /// 話題提供. 話題パラメータを確率にして、4つの話題(Option の中身)から自動で1つ選び、
        /// 「話題」シートからその話題のシナリオを呼ぶ. 中身に相手を書ける(例 TopicChoice,Najimi).
        /// </summary>
        TopicChoice,
        /// <summary>
        /// 会話選択. 魅力・度胸・優しさ・器用さ・ストレス・スマホ依存度(Option の中身)を見て自動で決まる.
        /// 比較条件(例 Appearance)か上限条件(例 Toughness>=50)のどちらか一方で書く. 決まり方は PersonalSelector を参照.
        /// </summary>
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
        /// <summary>話題提供の相手(TopicChoice の中身の2つ目. なければ null で、「話題」シートの相手が空の行だけを使う).</summary>
        public HeroineId? Heroine;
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
        /// <summary>話題(TopicChoice のときだけ. Entertainment / Incident / Politics / Technology).</summary>
        public ParameterId? Topic;
        /// <summary>比較条件のステータス(PersonalChoice のときだけ. 例 Appearance).</summary>
        public ParameterId? Compared;
        /// <summary>上限条件(PersonalChoice のときだけ. 例 Toughness>=50). Compared とどちらも null なら「どれも満たさないとき用」.</summary>
        public ParameterCondition Threshold;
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

        /// <summary>話題提供で使える話題の名前(エラー表示用).</summary>
        public static string TopicNames => string.Join(", ", ParameterIds.All.Where(ParameterIds.IsTopic));

        static readonly Regex ThresholdPattern = new Regex(@"^([A-Za-z][A-Za-z0-9]*)\s*>=\s*(\d+(?:\.\d+)?)$");

        /// <summary>会話選択で使えるステータスの名前(エラー表示用).</summary>
        public static string PersonalNames => string.Join(", ", ParameterIds.All.Where(ParameterIds.IsPersonal));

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

            /// <summary>命令の中身を読めなかった PersonalChoice の Option.</summary>
            readonly HashSet<ChoiceOption> unreadablePersonalOptions = new HashSet<ChoiceOption>();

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
                        var choice = new ChoiceNode { Row = rowNumber };
                        ParseChoiceArgument(rowNumber, argument, choice);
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
                        var block = blocks.Peek();
                        var option = new ChoiceOption { Row = rowNumber, Text = cells[ColTalk] };
                        if (block.Choice.Kind == ChoiceKind.TopicChoice)
                        {
                            if (argument.Length == 0) Error(rowNumber, $"TopicChoice の Option の命令の中身に話題を書いてください(使える話題: {TopicNames})");
                            else if (ParameterIds.TryParse(argument, out var topic) && ParameterIds.IsTopic(topic)) option.Topic = topic;
                            else Error(rowNumber, $"話題「{argument}」はありません(使える話題: {TopicNames})");
                        }
                        else if (block.Choice.Kind == ChoiceKind.PersonalChoice)
                        {
                            ParsePersonalOption(rowNumber, argument, option);
                        }
                        else if (argument.Length > 0)
                        {
                            Error(rowNumber, $"Option の命令の中身「{argument}」は今は書けません(別のシナリオへ移るときは中身の行に Next を書いてください)");
                        }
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
                        if (block.Choice.Kind == ChoiceKind.TopicChoice) CheckTopicChoice(block.Choice);
                        if (block.Choice.Kind == ChoiceKind.PersonalChoice) CheckPersonalChoice(block.Choice);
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

            // Choice の中身: 種類(空なら PickableChoice)。TopicChoice だけ、2つ目に相手を書ける.
            void ParseChoiceArgument(int rowNumber, string argument, ChoiceNode choice)
            {
                var parts = EventTable.SplitList(argument).ToList();
                choice.Kind = ChoiceKind.PickableChoice;
                if (parts.Count == 0) return;

                bool found = false;
                foreach (ChoiceKind kind in Enum.GetValues(typeof(ChoiceKind)))
                {
                    if (string.Equals(kind.ToString(), parts[0], StringComparison.Ordinal))
                    {
                        choice.Kind = kind;
                        found = true;
                    }
                }
                if (!found) Error(rowNumber, $"選択肢の種類「{parts[0]}」はありません(使える種類: {string.Join(", ", Enum.GetNames(typeof(ChoiceKind)))})");

                if (parts.Count >= 2)
                {
                    if (choice.Kind != ChoiceKind.TopicChoice) Error(rowNumber, $"{choice.Kind} の中身には種類だけを書いてください");
                    else if (HeroineIds.TryParse(parts[1], out var heroine)) choice.Heroine = heroine;
                    else Error(rowNumber, $"相手「{parts[1]}」はいません(使える名前: {HeroineIds.NameList})");
                }
                if (parts.Count >= 3) Error(rowNumber, "Choice の中身は「種類」か「TopicChoice,相手」の形で書いてください");
            }

            // 話題提供は、4つの話題を1つずつそろえる. 中身の行は書けない(話題のシナリオは「話題」シートで呼ぶ).
            void CheckTopicChoice(ChoiceNode choice)
            {
                foreach (var option in choice.Options)
                {
                    if (option.Body.Count > 0)
                        Error(option.Row, "TopicChoice の Option の下には行を書けません(話題で流すシナリオは ゲームデータ.xlsx の「話題」シートに書きます)");
                }
                var topics = choice.Options.Where(o => o.Topic.HasValue).Select(o => o.Topic.Value).ToList();
                foreach (var dup in topics.GroupBy(t => t).Where(g => g.Count() > 1))
                    Error(choice.Row, $"TopicChoice に話題 {dup.Key} が2つあります");
                var missing = ParameterIds.All.Where(ParameterIds.IsTopic).Where(t => !topics.Contains(t)).ToList();
                if (missing.Count > 0)
                    Error(choice.Row, $"TopicChoice には4つの話題を1つずつ書いてください(足りない話題: {string.Join(", ", missing)})");
            }

            // 会話選択の Option の中身: 「Appearance」(比較条件) / 「Toughness>=50」(上限条件) / 空(どれも満たさないとき用).
            void ParsePersonalOption(int rowNumber, string argument, ChoiceOption option)
            {
                if (argument.Length == 0) return;

                var m = ThresholdPattern.Match(argument);
                string name = m.Success ? m.Groups[1].Value : argument;
                // 読めなかった行は印を付けて、CheckPersonalChoice で「中身が空」と取り違えないようにする.
                if (!ParameterIds.TryParse(name, out var id) || !ParameterIds.IsPersonal(id))
                {
                    unreadablePersonalOptions.Add(option);
                    Error(rowNumber, $"PersonalChoice の Option の命令の中身「{argument}」は読めません" +
                                     $"(「Appearance」か「Toughness>=50」の形で書いてください。使える名前: {PersonalNames})");
                    return;
                }
                if (!m.Success)
                {
                    option.Compared = id;
                    return;
                }
                option.Threshold = new ParameterCondition
                {
                    Parameter = id,
                    Operator = ">=",
                    Value = float.Parse(m.Groups[2].Value, CultureInfo.InvariantCulture),
                };
                if (option.Threshold.Value > ParameterIds.Max(id))
                    Error(rowNumber, $"上限条件「{argument}」は満たせません({id} は {ParameterIds.Max(id)} までです)");
            }

            // 会話選択は、比較条件か上限条件のどちらか一方で書く. 必ずどれかに決まり、選ばれることのない Option がないようにする.
            void CheckPersonalChoice(ChoiceNode choice)
            {
                // 読めない Option があるときは、その書き間違いを直してもらうのが先(組み合わせのエラーは出さない).
                if (choice.Options.Count == 0 || choice.Options.Any(unreadablePersonalOptions.Contains)) return;

                var compared = choice.Options.Where(o => o.Compared.HasValue).ToList();
                var thresholds = choice.Options.Where(o => o.Threshold != null).ToList();
                var fallbacks = choice.Options.Where(o => !o.Compared.HasValue && o.Threshold == null).ToList();

                if (compared.Count > 0 && thresholds.Count > 0)
                {
                    Error(choice.Row, "PersonalChoice に比較条件(例 Appearance)と上限条件(例 Toughness>=50)は混ぜられません(どちらか一方にしてください)");
                    return;
                }
                if (compared.Count == 0 && thresholds.Count == 0)
                {
                    Error(choice.Row, "PersonalChoice の Option の命令の中身に、比較条件(例 Appearance)か上限条件(例 Toughness>=50)を書いてください");
                    return;
                }

                if (compared.Count > 0)
                {
                    foreach (var o in fallbacks)
                        Error(o.Row, "比較条件の PersonalChoice では、Option の命令の中身を空にできません(選ばれることがありません)");
                    foreach (var dup in compared.GroupBy(o => o.Compared.Value).Where(g => g.Count() > 1))
                        Error(dup.ElementAt(1).Row, $"比較条件 {dup.Key} が2つあります(下のほうは選ばれることがありません)");
                    return;
                }

                if (fallbacks.Count == 0)
                    Error(choice.Row, "上限条件の PersonalChoice には、どれも満たさないとき用に、命令の中身が空の Option を1つ書いてください");
                foreach (var o in fallbacks.Skip(1))
                    Error(o.Row, "命令の中身が空の Option は1つだけにしてください");
                // 上の行から見るので、同じステータスは必要な値が大きいものを上に書かないと選ばれない.
                for (int i = 1; i < thresholds.Count; i++)
                {
                    var hidden = thresholds[i].Threshold;
                    var above = thresholds.Take(i).FirstOrDefault(o => o.Threshold.Parameter == hidden.Parameter && o.Threshold.Value <= hidden.Value);
                    if (above != null)
                        Error(thresholds[i].Row, $"上限条件 {hidden} は、上の行の {above.Threshold} が先に選ばれるため、選ばれることがありません(必要な値が大きいほうを上に書いてください)");
                }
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
