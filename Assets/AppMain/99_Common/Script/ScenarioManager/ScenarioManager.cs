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

    // シナリオ開始
    public async UniTask StartScenario(string scenarioId)
    {
        currentScenarioId = scenarioId;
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

                string next = await Play(script);

                // 最後まで(または Next まで)見たことを記録する(イベントの発生条件や「週1回まで」の判定に使う).
                GameSession.Current.MarkScenarioFinished(currentScenarioId);
                currentScenarioId = next;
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
    private async UniTask<string> Play(ScenarioScript script)
    {
        var runner = new ScenarioRunner(script, GameSession.Current);
        while (true)
        {
            var step = runner.Next();
            switch (step.Kind)
            {
                case ScenarioStepKind.Line:
                    await talkWindow.ShowLine(ScenarioLoader.ToStoryData(step.Line, playerName));
                    break;

                case ScenarioStepKind.Choice:
                    runner.Choose(await Choose(step.Choice));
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

        switch (choice.Kind)
        {
            case ChoiceKind.TopicChoice:
            case ChoiceKind.PersonalChoice:
                // TODO: 話題パラメータ/人間パラメータを参照する選び方はこれから作る. 今はプレイヤーが自由に選ぶ.
                Debug.Log($"{choice.Kind} の選び方はまだないため、PickableChoice と同じように選びます({choice.Row}行目)");
                break;
        }

        int index = await talkWindow.ShowChoice(question, options);
        // 念のため範囲に収める(ボタンが作れなかったときは -1 が返る).
        return Mathf.Clamp(index, 0, options.Length - 1);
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
