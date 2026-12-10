using System;
using System.Collections.Generic;

namespace AILeadYou.GameData
{
    /// <summary>ScenarioRunner.Next() が返す、次にすること.</summary>
    public enum ScenarioStepKind
    {
        /// <summary>セリフを1行見せる(Line).</summary>
        Line,
        /// <summary>選択肢を出す(Choice). 選ばれたら Choose(番号) を呼ぶ.</summary>
        Choice,
        /// <summary>シナリオが終わった. NextScenarioId があればそのシナリオへ移る.</summary>
        End,
    }

    public class ScenarioStep
    {
        public ScenarioStepKind Kind;
        public LineNode Line;
        public ChoiceNode Choice;
        /// <summary>End のとき: Next で移る先(なければ null で、そのまま終わる).</summary>
        public string NextScenarioId;
    }

    /// <summary>
    /// ScenarioScript を上から順に進める. 画面には触らない(Unityに依存しない)ので、EditModeテストで確かめられる.
    /// 行に書かれた効果(Flag/Unflag/Param)は、その行に来たときに GameState へ反映する.
    ///
    /// 使い方: Next() を End が返るまで呼ぶ. Line ならセリフを見せ、Choice ならボタンを出して Choose(番号) を呼ぶ.
    /// </summary>
    public class ScenarioRunner
    {
        readonly GameState state;

        // 進めている途中の行のまとまり(一番上が今いるところ).
        class Frame
        {
            public List<ScenarioNode> Nodes;
            public int Index;
        }

        readonly Stack<Frame> frames = new Stack<Frame>();
        ChoiceNode waitingChoice;
        ScenarioStep pendingEnd;
        bool finished;

        public ScenarioRunner(ScenarioScript script, GameState state)
        {
            if (script == null) throw new ArgumentNullException(nameof(script));
            this.state = state ?? throw new ArgumentNullException(nameof(state));
            frames.Push(new Frame { Nodes = script.Nodes });
        }

        /// <summary>次にすることを返す. 終わったあとは End を返し続ける.</summary>
        public ScenarioStep Next()
        {
            if (waitingChoice != null) throw new InvalidOperationException("選択肢の結果を Choose で渡してください");
            if (pendingEnd != null) return Finish(pendingEnd);
            if (finished) return new ScenarioStep { Kind = ScenarioStepKind.End };

            while (frames.Count > 0)
            {
                var frame = frames.Peek();
                if (frame.Index >= frame.Nodes.Count)
                {
                    frames.Pop();
                    continue;
                }

                var node = frame.Nodes[frame.Index++];
                switch (node)
                {
                    case LineNode line:
                    {
                        Apply(line);
                        ScenarioStep end = null;
                        if (line.NextScenarioId != null || line.EndsScenario)
                            end = new ScenarioStep { Kind = ScenarioStepKind.End, NextScenarioId = line.NextScenarioId, Line = line };

                        if (line.HasLine)
                        {
                            // セリフを見せてから終える.
                            pendingEnd = end;
                            return new ScenarioStep { Kind = ScenarioStepKind.Line, Line = line };
                        }
                        if (end != null) return Finish(end);
                        break;
                    }

                    case IfNode ifNode:
                    {
                        var branch = ifNode.Matches(state) ? ifNode.Then : ifNode.Else;
                        if (branch.Count > 0) frames.Push(new Frame { Nodes = branch });
                        break;
                    }

                    case ChoiceNode choice:
                        waitingChoice = choice;
                        return new ScenarioStep { Kind = ScenarioStepKind.Choice, Choice = choice, Line = choice.Question };
                }
            }

            return Finish(new ScenarioStep { Kind = ScenarioStepKind.End });
        }

        /// <summary>出した選択肢のうち、選ばれたものの番号(0始まり)を渡す.</summary>
        public void Choose(int index)
        {
            if (waitingChoice == null) throw new InvalidOperationException("選択肢を待っていません");
            if (index < 0 || index >= waitingChoice.Options.Count) throw new ArgumentOutOfRangeException(nameof(index));
            var body = waitingChoice.Options[index].Body;
            waitingChoice = null;
            // 中身を流し終わったら EndChoice の下へ合流する(今のまとまりの続き).
            if (body.Count > 0) frames.Push(new Frame { Nodes = body });
        }

        ScenarioStep Finish(ScenarioStep end)
        {
            pendingEnd = null;
            finished = true;
            frames.Clear();
            return end;
        }

        void Apply(LineNode line)
        {
            foreach (var f in line.FlagsToSet) state.SetFlag(f, true);
            foreach (var f in line.FlagsToClear) state.SetFlag(f, false);
            foreach (var p in line.ParameterChanges) p.Apply(state);
        }
    }
}
