using System;
using UnityEngine;
using System.Collections.Generic;
using Cysharp.Threading.Tasks;


// シナリオノード（分岐の設定）
// シナリオ本文は Resources/Scenarios/<scenarioId>.csv から読むので、sheetId / sheetName は使っていない(既存アセットとの互換のため残している).
// TODO: 分岐はシナリオのシート内に書く形へ移行予定.
[System.Serializable]
public class ScenarioNode
{
    public string sheetId;
    public string sheetName;
    public string scenarioId;
    public string[] nextScenarioIds; // 分岐先のシナリオID
}

// シナリオ管理クラス
public class ScenarioManager : MonoBehaviour
{
    [SerializeField] private TalkWindow talkWindow = null;
    [SerializeField] private GameView gameView = null;

    // 分岐の設定（なくても再生できる。ない場合は1つのシナリオを流して終わる）
    [SerializeField] private ScenarioConfig scenarioConfig = null;

    // <User> を置き換えるプレイヤー名.
    // TODO: 名前入力とセーブに対応したら、セーブデータから取る.
    [SerializeField] private string playerName = "山田太郎";

    // 再生中のシナリオID
    private string currentScenarioId = null;

    // シナリオ開始
    public async UniTask StartScenario(string scenarioId)
    {
        currentScenarioId = scenarioId;
        await PlayCurrentScenario();
    }

    // 現在のシナリオを再生
    private async UniTask PlayCurrentScenario()
    {
        try
        {
            // 同梱したCSVから読み込み
            var data = ScenarioLoader.Load(currentScenarioId, playerName);
            if (data == null)
            {
                // 読み込めなかった場合は止まらずに育成画面へ戻る.
                Debug.LogError($"シナリオ {currentScenarioId} を読み込めませんでした。シナリオを終了します。");
                await OnScenarioEnd();
                return;
            }

            // 背景設定
            await talkWindow.SetBg(data[0].Place, true);

            // 会話開始
            await talkWindow.Open();
            var response = await talkWindow.TalkStart(data);

            // 最後まで見たことを記録する(イベントの発生条件や「週1回まで」の判定に使う).
            GameSession.Current.MarkScenarioFinished(currentScenarioId);

            // 次のシナリオへ進む
            await ProcessResponse(response);
        }
        catch (System.OperationCanceledException)
        {
            Debug.Log($"シナリオ {currentScenarioId} がキャンセルされました");
        }
    }

    // 選択結果から次のシナリオIDを決める(なければ null)
    private string GetNextScenarioId(List<int> response)
    {
        var node = scenarioConfig != null ? scenarioConfig.GetScenarioNode(currentScenarioId) : null;
        if (node == null || node.nextScenarioIds == null) return null;

        if (response == null || response.Count == 0)
        {
            // 選択肢がなく、次が1つだけならそのまま進む
            return node.nextScenarioIds.Length == 1 ? node.nextScenarioIds[0] : null;
        }

        // 最初の選択肢の番号で分岐
        int choice = response[0];
        return choice >= 0 && choice < node.nextScenarioIds.Length ? node.nextScenarioIds[choice] : null;
    }

    // 選択結果を処理
    private async UniTask ProcessResponse(List<int> response)
    {
        string nextScenarioId = GetNextScenarioId(response);
        if (!string.IsNullOrEmpty(nextScenarioId))
        {
            currentScenarioId = nextScenarioId;
            await PlayCurrentScenario();
            return;
        }

        // シナリオ終了
        await talkWindow.Close();
        await OnScenarioEnd();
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

