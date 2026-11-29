using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Cysharp.Threading.Tasks;

public class GameView : ViewBase
{
    // トークウインドウ.
    [SerializeField] TalkWindow talkWindow = null;
    // メニューウィンドウ.
    [SerializeField] MenuWindow menuWindow = null;
    
    // シナリオマネージャー
    [SerializeField] ScenarioManager scenarioManager = null;

    // ホームから開始したときに流すオープニングのシナリオID.
    [SerializeField] string OpeningScenarioId = "Test_001";

    void Start()
    {

    }

    // -------------------------------------------------------
    // ビューオープン時コール.
    // -------------------------------------------------------
    public override void OnViewOpened()
    {
        base.OnViewOpened();
        PlayScenario().Forget();
    }

    // -------------------------------------------------------
    // 再生するシナリオを決めて再生する.
    // カレンダーのイベントから来た場合はそのシナリオ、ホームから来た場合はオープニング.
    // -------------------------------------------------------
    async UniTaskVoid PlayScenario()
    {
        string scenarioId = GameCalendar.CurrentEventScenarioId;
        if (string.IsNullOrEmpty(scenarioId))
        {
            scenarioId = OpeningScenarioId;
        }
        await scenarioManager.StartScenario(scenarioId);
    }

    // -------------------------------------------------------
    // ビュークローズ時コール.
    // -------------------------------------------------------
    public override void OnViewClosed()
    {
        base.OnViewClosed();
    }

    // -------------------------------------------------------
    // メニュー起動.
    // -------------------------------------------------------
    public void OnMenuButtonClicked()
    {
        menuWindow.Open().Forget();
    }
    // -------------------------------------------------------
    // メニュー閉じる.
    // -------------------------------------------------------
    public void OnCloseMenuButtonClicked()
    {
        menuWindow.Close().Forget();
    }
    // -------------------------------------------------------
    // タイトルへ戻る.
    // -------------------------------------------------------
    public void OnBackToTitleButtonClicked()
    {
        Scene.ChangeScene("00_Title").Forget();
    }
}
