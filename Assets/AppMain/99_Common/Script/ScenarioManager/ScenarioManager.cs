using System.Linq;
using UnityEngine;
using Cysharp.Threading.Tasks;
using AILeadYou.GameData;

// シナリオ管理クラス.
// シナリオのシートに書いた命令(選択肢・条件分岐・効果・Next)を ScenarioRunner で進め、
// セリフと選択肢を TalkWindow に出す. シナリオのつながりはすべてシートに書く.
public class ScenarioManager : MonoBehaviour
{
    [SerializeField] private TalkWindow talkWindow = null;
    [SerializeField] private GameView gameView = null;

    // <User> を置き換えるプレイヤー名.
    // TODO: 名前入力とセーブに対応したら、セーブデータから取る.
    [SerializeField] private string playerName = "山田太郎";

    // 再生中のシナリオID
    private string currentScenarioId = null;

    // 話題提供で呼んだシナリオが「終わったら End」だったとき、元のシナリオにも戻らずに終える.
    private bool endAllRequested = false;

    // シナリオ開始
    public async UniTask StartScenario(string scenarioId)
    {
        currentScenarioId = scenarioId;
        endAllRequested = false;
        bool windowOpened = false;
        try
        {
            // Next で次のシナリオへ移るあいだはウインドウを開いたまま続ける.
            while (!string.IsNullOrEmpty(currentScenarioId))
            {
                // 同梱したCSVから読み込み
                var script = ScenarioLoader.Load(currentScenarioId);
                if (script == null)
                {
                    // 読み込めなかった場合は止まらずに育成画面へ戻る.
                    Debug.LogError($"シナリオ {currentScenarioId} を読み込めませんでした。シナリオを終了します。");
                    break;
                }

                if (!windowOpened)
                {
                    // 最初の背景はフェードなしで出す.
                    var firstLine = script.AllNodes().OfType<LineNode>().FirstOrDefault(l => !string.IsNullOrEmpty(l.Cells[ScenarioScript.ColPlace]));
                    if (firstLine != null) await talkWindow.SetBg(ScenarioLoader.Clean(firstLine.Cells[ScenarioScript.ColPlace], playerName), true);
                    await talkWindow.Open();
                    talkWindow.BeginTalk();
                    windowOpened = true;
                }

                string next = await Play(script, currentScenarioId);

                // 最後まで(または Next まで)見たことを記録する(イベントの発生条件や「週1回まで」の判定に使う).
                GameSession.Current.MarkScenarioFinished(currentScenarioId);
                currentScenarioId = endAllRequested ? null : next;
            }

            if (windowOpened) await talkWindow.Close();
            await OnScenarioEnd();
        }
        catch (System.OperationCanceledException)
        {
            Debug.Log($"シナリオ {currentScenarioId} がキャンセルされました");
        }
    }

    // シナリオを1つ流す. Next で移る先のシナリオID(なければ null)を返す.
    private async UniTask<string> Play(ScenarioScript script, string scenarioId)
    {
        var runner = new ScenarioRunner(script, GameSession.Current);
        while (true)
        {
            // 話題のシナリオが「終わったら End」だったら、ここで終える.
            if (endAllRequested) return null;
            var step = runner.Next();
            switch (step.Kind)
            {
                case ScenarioStepKind.Line:
                    await talkWindow.ShowLine(ScenarioLoader.ToStoryData(step.Line, playerName));
                    break;

                case ScenarioStepKind.Choice:
                    if (step.Choice.Kind == ChoiceKind.TopicChoice)
                    {
                        int topicIndex = await ChooseTopic(step.Choice, scenarioId);
                        runner.Choose(topicIndex);
                        await PlayTopicScenario(step.Choice, topicIndex, scenarioId);
                    }
                    else if (step.Choice.Kind == ChoiceKind.PersonalChoice)
                    {
                        runner.Choose(await ChoosePersonal(step.Choice));
                    }
                    else
                    {
                        runner.Choose(await Choose(step.Choice));
                    }
                    break;

                case ScenarioStepKind.End:
                    return step.NextScenarioId;
            }
        }
    }

    // 選択肢を出して、選ばれた番号を返す.
    private async UniTask<int> Choose(ChoiceNode choice)
    {
        var question = choice.Question.HasLine ? ScenarioLoader.ToStoryData(choice.Question, playerName) : null;
        var options = choice.Options.Select(o => ScenarioLoader.Clean(o.Text, playerName)).ToArray();

        int index = await talkWindow.ShowChoice(question, options);
        // 念のため範囲に収める(ボタンが作れなかったときは -1 が返る).
        return Mathf.Clamp(index, 0, options.Length - 1);
    }

    // 会話選択: ステータスで決まる選択肢を光らせて見せ、その番号を返す.
    private async UniTask<int> ChoosePersonal(ChoiceNode choice)
    {
        var state = GameSession.Current;
        var question = choice.Question.HasLine ? ScenarioLoader.ToStoryData(choice.Question, playerName) : null;
        var labels = choice.Options
            .Select(o => $"{ScenarioLoader.Clean(o.Text, playerName)}  {PersonalSelector.StatusText(o, state)}".TrimEnd())
            .ToArray();

        int index = PersonalSelector.Pick(choice, state);
        Debug.Log($"会話選択: {labels[index]} に決まりました({choice.Row}行目)");
        await talkWindow.ShowPersonalChoice(question, labels, index);
        return index;
    }

    // 話題提供: 話題パラメータを確率にして話題を1つ選び、くじの演出を見せて、選ばれた番号を返す.
    private async UniTask<int> ChooseTopic(ChoiceNode choice, string scenarioId)
    {
        var state = GameSession.Current;
        var question = choice.Question.HasLine ? ScenarioLoader.ToStoryData(choice.Question, playerName) : null;
        var percentages = TopicSelector.Percentages(choice, state);
        var labels = choice.Options
            .Select((o, i) => $"{ScenarioLoader.Clean(o.Text, playerName)}  {Mathf.RoundToInt(percentages[i])}%")
            .ToArray();

        int index = TopicSelector.PickTopic(choice, state, TopicSelector.RandomFor(state.CurrentDate, scenarioId, choice.Row, 0));
        Debug.Log($"話題提供: {choice.Options[index].Topic}({Mathf.RoundToInt(percentages[index])}%)に決まりました");
        await talkWindow.ShowTopicRoulette(question, labels, index);
        return index;
    }

    // 話題提供: 決まった話題のシナリオを「話題」シートから選んで流す.
    // 終わったら元のシナリオに戻る(「終わったら」が End なら、元のシナリオも終える).
    private async UniTask PlayTopicScenario(ChoiceNode choice, int index, string scenarioId)
    {
        var state = GameSession.Current;
        var topic = choice.Options[index].Topic.Value;
        var date = state.CurrentDate;
        var context = new EventContext
        {
            Date = date,
            IsHoliday = GameCalendar.IsHolidayDate(date),
            IsPublicHoliday = GameCalendar.IsPublicHolidayDate(date),
        };
        var picked = TopicSelector.SelectScenario(GameSession.Topics, state, topic, choice.Heroine, context,
                                                  TopicSelector.RandomFor(date, scenarioId, choice.Row, 1));
        if (picked == null)
        {
            Debug.LogWarning($"話題提供: 相手 {choice.Heroine?.ToString() ?? "(なし)"}・話題 {topic} で今呼べるシナリオがないため、続きへ進みます({scenarioId} {choice.Row}行目)");
            return;
        }

        Debug.Log($"話題提供: {picked.ScenarioId} を流します");
        string id = picked.ScenarioId;
        // 呼んだシナリオの中で Next したら、その先まで流してから戻る.
        while (!string.IsNullOrEmpty(id) && !endAllRequested)
        {
            var script = ScenarioLoader.Load(id);
            if (script == null)
            {
                Debug.LogError($"シナリオ {id} を読み込めませんでした。元のシナリオへ戻ります。");
                break;
            }
            string next = await Play(script, id);
            state.MarkScenarioFinished(id);
            id = next;
        }
        if (picked.EndsAfter) endAllRequested = true;
    }

    // シナリオ終了時の処理
    private async UniTask OnScenarioEnd()
    {
        Debug.Log("シナリオが終了しました");
        // イベントは終了済みにしてから育成画面へ戻る.
        // 進行の再開は03_TrainingのTrainingView.OnViewOpenedが行う.
        GameCalendar.ClearCurrentEvent();
        // シナリオが終わったら自動セーブ.
        GameSession.Save();
        await gameView.Scene.ChangeScene("03_Training");
    }
}
