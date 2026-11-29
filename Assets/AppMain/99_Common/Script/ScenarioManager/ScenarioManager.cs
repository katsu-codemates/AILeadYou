using System;
using UnityEngine;
using System.Collections.Generic;
using Cysharp.Threading.Tasks;


// シナリオノード（1つのシナリオシーンを表現）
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
    [SerializeField] private SpreadSheetReader spreadSheetReader = null;
    [SerializeField] private TalkWindow talkWindow = null;
    [SerializeField] private GameView gameView = null;

    // シナリオ設定ファイル（ScriptableObjectで管理）
    [SerializeField] private ScenarioConfig scenarioConfig = null;

    
    private ScenarioNode currentNode = null;
    
    // シナリオ開始
    public async UniTask StartScenario(string scenarioId)
    {
        if (scenarioConfig == null)
        {
            Debug.LogError("ScenarioConfigが設定されていません。");
            await OnScenarioEnd();
            return;
        }
        currentNode = scenarioConfig.GetScenarioNode(scenarioId);
        if (currentNode == null)
        {
            // 見つからない場合は画面が止まらないよう育成画面へ戻る.
            Debug.LogError($"シナリオが見つかりません: {scenarioId}");
            await OnScenarioEnd();
            return;
        }

        await PlayCurrentNode();
    }
    
    // 現在のノードを再生
    private async UniTask PlayCurrentNode()
    {
        if (currentNode == null) return;
        
        try
        {
            // スプレッドシートからデータを読み込み
            var data = await spreadSheetReader.LoadSpreadSheet(currentNode.sheetId, currentNode.sheetName);
            if (data == null || data.Count == 0)
            {
                // 読み込めなかった場合は止まらずに育成画面へ戻る.
                Debug.LogError($"シナリオ {currentNode.scenarioId} (sheet={currentNode.sheetName}) のデータを読み込めませんでした。シナリオを終了します。");
                await OnScenarioEnd();
                return;
            }
            
            // 背景設定
            await talkWindow.SetBg(data[0].Place, true);
            
            // 会話開始
            await talkWindow.Open();
            var response = await talkWindow.TalkStart(data);
            
            // 次のノードへ進む
            await ProcessResponse(response);
        }
        catch (System.OperationCanceledException e)
        {
            Debug.Log($"シナリオ {currentNode.scenarioId} がキャンセルされました: {e}");
        }
    }
    
    // 選択結果を処理
    private async UniTask ProcessResponse(List<int> response)
    {
        if (response == null || response.Count == 0)
        {
            if (currentNode.nextScenarioIds != null && currentNode.nextScenarioIds.Length == 1)
            {
                string nextScenarioId = currentNode.nextScenarioIds[0];
                if (!string.IsNullOrEmpty(nextScenarioId))
                {
                    currentNode = scenarioConfig.GetScenarioNode(nextScenarioId);
                    if (currentNode != null)
                    {
                        await PlayCurrentNode();
                        return;
                    }
                }
            }
            
            // 次のノードがない場合はシナリオ終了
            await talkWindow.Close();
            await OnScenarioEnd();
            return;
        }
        
        int choice = response[0];
        
        // 次のノードが存在するかチェック
        if (currentNode.nextScenarioIds != null && choice < currentNode.nextScenarioIds.Length)
        {
            string nextScenarioId = currentNode.nextScenarioIds[choice];
            if (!string.IsNullOrEmpty(nextScenarioId))
            {
                currentNode = scenarioConfig.GetScenarioNode(nextScenarioId);
                if (currentNode != null)
                {
                    await PlayCurrentNode();
                    return;
                }
            }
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
        await gameView.Scene.ChangeScene("03_Training");
    }
}

