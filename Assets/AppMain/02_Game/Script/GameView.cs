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

    private bool isPlayingEventScenario = false;

    void Start()
    {

    }

    // -------------------------------------------------------
    // ビューオープン時コール.
    // -------------------------------------------------------
    public override async void OnViewOpened()
    {
        base.OnViewOpened();
        // シナリオ開始（シナリオIDを指定するだけ）
        await scenarioManager.StartScenario("Test_001");
        // GameSceneが読み込まれた時、イベントシナリオがあるかチェック
        if (!string.IsNullOrEmpty(GameCalendar.CurrentEventScenarioId))
        {
            isPlayingEventScenario = true;
            await scenarioManager.StartScenario(GameCalendar.CurrentEventScenarioId);
            
        }
        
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
