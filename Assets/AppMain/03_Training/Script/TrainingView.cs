using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Cysharp.Threading.Tasks;
using DG.Tweening;
using UnityEngine.UI;
using TMPro;
using UnityEngine.Events;
using System.Threading.Tasks;
using AILeadYou.GameData;

public class TrainingView : ViewBase
{
    // メニューウィンドウ
    [SerializeField] MenuWindow menuWindow = null;

    // パラメータ管理
    [SerializeField] PlayerParameter playerParameter = null;

    // -----------------------------
    // 行動管理
    // -----------------------------
    [SerializeField] MailAppWindow mailAppWindow = null;
    // -----------------------------


    // カレンダー管理
    [SerializeField] GameCalendar gameCalendar = null;

    // 調整用の数字(デートに誘ったときのスマホ依存度の増減など)
    [SerializeField] DateSettings dateSettings = null;

    // トレーニングアニメーション
    [SerializeField] TrainingAnimaition trainingAnimaition = null;
    // トレーニングテキスト
    [SerializeField] TextMeshProUGUI trainingMenuText = null;
    // 変化するパラメータの値
    float gotParam = 0f;
    float gotAddiction = 10f;
    float gotStress = 10f;

    // おすすめトピック画面
    [SerializeField] GameObject suggestedTopic = null;
    // おすすめトピック
    string suggestedTopicName = "";
    bool isSuggestedTopicDecided;
    // おすすめトピックテキスト
    [SerializeField] TextMeshProUGUI suggestedTopicText = null;

    // 地図
    [SerializeField] GameObject map = null;

    // 行動(トレーニングの演出など)の実行中かどうか
    bool isActionRunning = false;
    // メール画面
    [SerializeField] GameObject mailMenu = null;

    // -------------------------------------------------------
    // ビューオープン時コール.
    // -------------------------------------------------------
    public override void OnViewOpened()
    {
        base.OnViewOpened();
        LoadParameters();
        if (gameCalendar.IsTodayDone)
        {
            // 放課後・外出のイベントから戻ったところなので、その日は終わり. 次の日へ進む.
            CommonEventAfter();
        }
        else
        {
            // その日のイベントや平日の自動進行を再開する.
            gameCalendar.ResumeProgress();
        }
    }

    // --------------------------------------------
    // ウインドウを開く.
    // --------------------------------------------
    async UniTask Open()
    {
        Transition.gameObject.SetActive(true);
        await Transition.TransitionInWait();
    }

    // -------------------------------------------------------
    // ビュークローズ時コール.
    // -------------------------------------------------------
    public override void OnViewClosed()
    {
        // 育成画面を出るときに自動セーブ.
        SaveProgress();
        base.OnViewClosed();
    }

    // --------------------------------------------
    // ウインドウを閉じる.
    // --------------------------------------------
    async UniTask Close()
    {
        await Transition.TransitionOutWait();
        Transition.gameObject.SetActive(false);
    }
    // -------------------------------------------------------
    // メニュー起動.
    // -------------------------------------------------------
    public void OnMenuButtonClicked()
    {
        menuWindow.Open().Forget();
    }
    // -------------------------------------------------------
    // タイトルへ戻る.
    // -------------------------------------------------------
    public void OnBackToTitleButtonClicked()
    {
        Scene.ChangeScene("00_Title").Forget();
    }

    // --------------------------------------------
    // ゲームの状態(GameSession)から読み込み
    // --------------------------------------------
    private void LoadParameters()
    {
        var state = GameSession.Current;
        playerParameter.LoadParameters(state);
        gameCalendar.LoadDate(state);
    }
    // --------------------------------------------
    // 今のパラメータと日付をゲームの状態に書き込んでセーブする.
    // (日付が進んだとき(GameCalendarから)と、育成画面を出るときに呼ぶ)
    // --------------------------------------------
    public void SaveProgress()
    {
        var state = GameSession.Current;
        playerParameter.SaveParameters(state);
        gameCalendar.SaveDate(state);
        GameSession.Save();
    }

    // --------------------------------------------
    // トレーニング評価
    // --------------------------------------------
    private float TrainingAssignment()
    {
        float[] assignment = new float[4];
        assignment[0] = 10f + playerParameter.Stress / 4; // so-so
        assignment[1] = 50f; // good
        assignment[2] = 30f; // great
        assignment[3] = 10f - playerParameter.Stress / 20; // perfect

        float result = Choose(assignment);

        return result;
    }
    float Choose(float[] probs)
    {
        float total = 0f;
        foreach (float elem in probs)
        {
            total += elem;
        }

        float randomPoint = Random.value * total;

        for (int i = 0; i < probs.Length; i++)
        {
            if (randomPoint < probs[i])
            {
                return i;
            }
            else
            {
                randomPoint -= probs[i];
            }
        }

        return probs.Length - 1;
    }

    // ============================================
    // トレーニング実行
    // ============================================
    private async UniTask ExecuteTraining(UnityAction parameterChanges, string logMessage)
    {
        isActionRunning = true;
        CommonEventBefore();
        float trainingResult = TrainingAssignment();
        switch (trainingResult)
        {
            case 0: gotParam = 2f; break;
            case 1: gotParam = 5f; break;
            case 2: gotParam = 7f; break;
            case 3: gotParam = 10f; break;
            default: Debug.LogWarning("不正な確率"); break;
        }
        try
        {
            await trainingAnimaition.AnimationWait(trainingResult);
            parameterChanges?.Invoke();
            Debug.Log(logMessage);
        }
        finally
        {
            isActionRunning = false;
        }
        CommonEventAfter();
    }

    /// <summary>
    /// 平日にランダムで行動を選択して実行する
    /// TODO: 後で重み付きランダムに変更可能
    /// </summary>
    public void ExecuteRandomWeekdayAction()
    {
        // ランダムで行動を選択(0-3の4種類)
        float[] randomAction = new float[4];
        randomAction[0] = 25f; // entertainment
        randomAction[1] = 25f; // incident
        randomAction[2] = 25f; // politics
        randomAction[3] = 25f; // technology

        switch (suggestedTopicName)
        {
            case "芸能・エンタメ":
                randomAction[0] += playerParameter.Addiction / 2;
                break;
            case "事件・事故":
                randomAction[1] += playerParameter.Addiction / 2;
                break;
            case "政治・経済":
                randomAction[2] += playerParameter.Addiction / 2;
                break;
            case "テクノロジー":
                randomAction[3] += playerParameter.Addiction / 2;
                break;
            
        }

        float action = Choose(randomAction);

        // ランダムに選ばれた行動を実行
        switch (action) 
        {
            case 0:
                Debug.Log("平日行動: 芸能・エンタメ");
                SearchEntertainment().Forget();
                break;
            case 1:
                Debug.Log("平日行動: 事件・事故");
                SearchIncident().Forget();
                break;
            case 2:
                Debug.Log("平日行動: 政治・経済");
                SearchPolitics().Forget();
                break;
            case 3:
                Debug.Log("平日行動: テクノロジー");
                SearchTechnology().Forget();
                break;
            default:
                Debug.LogWarning("不正な行動番号");
                gameCalendar.OnWeekdayActionComplete();
                break;
        }
    }

    // --------------------------------------------
    // 芸能・エンタメを調べる.
    // --------------------------------------------
    public void OnSearchEntertainmentButtonClicked()
    {
        if (!CanAcceptPlayerAction()) return;
        SearchEntertainment().Forget();
    }
    private async UniTask SearchEntertainment()
    {
        trainingMenuText.text = "芸能・エンタメを調べる";
        await ExecuteTraining(() =>
        {
            playerParameter.IncreaseEntertainment(gotParam);
            playerParameter.IncreaseAppearance(gotParam);
            if (gameCalendar.IsAutoProgressing == false)
            {
                playerParameter.IncreaseAddiction(gotAddiction);
            }
        }, "Entertainment");
    }

    // --------------------------------------------
    // 事件・事故を調べる.
    // --------------------------------------------
    public void OnSearchIncidentButtonClicked()
    {
        if (!CanAcceptPlayerAction()) return;
        SearchIncident().Forget();
    }
    private async UniTask SearchIncident()
    {
        trainingMenuText.text = "事件・事故を調べる";
        await ExecuteTraining(() =>
        {
            playerParameter.IncreaseIncident(gotParam);
            playerParameter.IncreaseToughness(gotParam);
            if (gameCalendar.IsAutoProgressing == false)
            {
                playerParameter.IncreaseAddiction(gotAddiction);
            }
            playerParameter.IncreaseStress(gotStress);
        }, "Incident");
    }

    // --------------------------------------------
    // 政治・経済を調べる.
    // --------------------------------------------
    public void OnSearchPoliticsButtonClicked()
    {
        if (!CanAcceptPlayerAction()) return;
        SearchPolitics().Forget();
    }
    private async UniTask SearchPolitics()
    {
        trainingMenuText.text = "政治・経済を調べる";
        await ExecuteTraining(() =>
        {
            playerParameter.IncreasePolitics(gotParam);
            playerParameter.IncreaseKindness(gotParam);
            if (gameCalendar.IsAutoProgressing == false)
            {
                playerParameter.IncreaseAddiction(gotAddiction);
            }
        }, "Politics");
    }

    // --------------------------------------------
    // テクノロジーを調べる.
    // --------------------------------------------
    public void OnSearchTechnologyButtonClicked()
    {
        if (!CanAcceptPlayerAction()) return;
        SearchTechnology().Forget();
    }
    private async UniTask SearchTechnology()
    {
        trainingMenuText.text = "テクノロジーを調べる";
        await ExecuteTraining(() =>
        {
            playerParameter.IncreaseTechnology(gotParam);
            playerParameter.IncreaseIntelligence(gotParam);
            if (gameCalendar.IsAutoProgressing == false)
            {
                playerParameter.IncreaseAddiction(gotAddiction);
            }
        }, "Technology");
    }

    // --------------------------------------------
    // 外出する.
    // --------------------------------------------
    public void OnGoOutButtonClicked()
    {
        if (!CanAcceptPlayerAction()) return;
        map.gameObject.SetActive(true);
    }
    public void OnCloseMapButtonClicked()
    {
        map.gameObject.SetActive(false);
    }
    public void OnSalonButtonClicked()
    {
        if (!CanAcceptPlayerAction()) return;
        playerParameter.IncreaseAppearance(10f);
        playerParameter.DecreaseStress(gotStress);
        map.gameObject.SetActive(false);
        FinishOuting(PlaceId.Gym);
    }
    public void OnAmusementParkButtonClicked()
    {
        if (!CanAcceptPlayerAction()) return;
        playerParameter.IncreaseToughness(10f);
        playerParameter.DecreaseStress(gotStress);
        map.gameObject.SetActive(false);
        FinishOuting(PlaceId.Amusement);
    }
    public void OnOrphanageButtuonClicked()
    {
        if (!CanAcceptPlayerAction()) return;
        playerParameter.IncreaseKindness(10f);
        playerParameter.DecreaseStress(gotStress);
        map.gameObject.SetActive(false);
        FinishOuting(PlaceId.Orphanage);
    }
    public void OnGameCenterButtonClicked()
    {
        if (!CanAcceptPlayerAction()) return;
        playerParameter.IncreaseIntelligence(10f);
        playerParameter.DecreaseStress(gotStress);
        map.gameObject.SetActive(false);
        FinishOuting(PlaceId.Museum);
    }
    public void OnSuperMarketButtonClicked()
    {
        if (!CanAcceptPlayerAction()) return;
        map.gameObject.SetActive(false);
        FinishOuting(PlaceId.GStore);
    }
    // --------------------------------------------
    // 外出の締め. 外出先のイベント(Outing)があればシナリオへ行き、なければ次の日へ進む.
    // 今のボタンは仕様書の場所に対応させている: サロン→Gym, 遊園地→Amusement, 児童養護施設→Orphanage,
    // ゲームセンター→Museum, スーパー→GStore.
    // --------------------------------------------
    void FinishOuting(PlaceId place)
    {
        if (gameCalendar.TryTriggerOutingEvent(place)) return;
        CommonEventAfter();
    }
    // --------------------------------------------
    // デートに誘う.
    // --------------------------------------------
    public void OnInviteGirlsButtonClicked()
    {
        if (!CanAcceptPlayerAction()) return;
        InviteGirl().Forget();
    }
    // メール画面で相手を選んで誘う. 誘ったら(OKでも断られても)その日の行動は終わり.
    // やめたとき・誘えなかったとき(予約がある、誘える相手がいない)は何も使わない.
    private async UniTask InviteGirl()
    {
        isActionRunning = true;
        DateInviteResult result;
        try
        {
            // 誘った日から予約日を決めるので、今の日付をゲームの状態にそろえておく.
            gameCalendar.SaveDate(GameSession.Current);
            result = await mailAppWindow.OpenForInvite(gameCalendar.IsHoliday);
        }
        finally
        {
            isActionRunning = false;
        }
        if (result == null) return;

        CommonEventBefore();
        trainingMenuText.text = $"{HeroineIds.DisplayName(result.Heroine)}をデートに誘う";
        if (result.StressChange > 0f) playerParameter.IncreaseStress(result.StressChange);
        else if (result.StressChange < 0f) playerParameter.DecreaseStress(-result.StressChange);
        if (dateSettings != null) ChangeAddiction(dateSettings.inviteAddiction);
        else Debug.LogError("TrainingView に DateSettings が設定されていないため、誘ったときのスマホ依存度を変えません");
        CommonEventAfter();
    }
    // --------------------------------------------
    // スマホ依存度(GameCalendar の「休日を無駄にする」判定で使う).
    // --------------------------------------------
    public float Addiction => playerParameter.Addiction;
    // スマホ依存度を増減する(マイナスで減る). 画面のパラメータを通すので、セーブにもそのまま入る.
    public void ChangeAddiction(float delta)
    {
        if (delta > 0f) playerParameter.IncreaseAddiction(delta);
        else if (delta < 0f) playerParameter.DecreaseAddiction(-delta);
    }
    // --------------------------------------------
    // 休日を無駄にした日(Wasted のシナリオがないとき). 1行だけ知らせて次の日へ進む.
    // --------------------------------------------
    public void ShowWastedDay()
    {
        CommonEventBefore();
        trainingMenuText.text = "スマホを見ていたら1日が終わった";
        CommonEventAfter();
    }
    // --------------------------------------------
    // バイトをする.
    // --------------------------------------------
    public void OnParttimeButtonClicked()
    {
        if (!CanAcceptPlayerAction()) return;
        CommonEventBefore();
        trainingMenuText.text = "バイトをする";
        playerParameter.IncreaseStress(gotStress);
        playerParameter.DecreaseAddiction(gotAddiction);
        Debug.Log("Parttime");
        CommonEventAfter();
    }
    // --------------------------------------------
    // 休息をとる.
    // --------------------------------------------
    public void OnRestButtonClicked()
    {
        if (!CanAcceptPlayerAction()) return;
        CommonEventBefore();
        trainingMenuText.text = "休息をとる";
        playerParameter.DecreaseStress(gotStress);
        playerParameter.DecreaseAddiction(gotAddiction);
        Debug.Log("Rest");
        CommonEventAfter();
    }

    // --------------------------------------------
    // 芸能・エンタメをおすすめする
    // --------------------------------------------
    public void OnSuggestEntertainmentButtonClicked()
    {
        suggestedTopicName = "芸能・エンタメ";
        suggestedTopic.gameObject.SetActive(false);
        suggestedTopicText.text = suggestedTopicName;
        isSuggestedTopicDecided = true;
    }
    // --------------------------------------------
    // 事件・事故をおすすめする
    // --------------------------------------------
    public void OnSuggestIncidentButtonClicked()
    {
        suggestedTopicName = "事件・事故";
        suggestedTopic.gameObject.SetActive(false);
        suggestedTopicText.text = suggestedTopicName;
        isSuggestedTopicDecided = true;
    }
    // --------------------------------------------
    // 政治・経済をおすすめする
    // --------------------------------------------
    public void OnSuggestPoliticsButtonClicked()
    {
        suggestedTopicName = "政治・経済";
        suggestedTopic.gameObject.SetActive(false);
        suggestedTopicText.text = suggestedTopicName;
        isSuggestedTopicDecided = true;
    }
    // --------------------------------------------
    // テクノロジーをおすすめする
    // --------------------------------------------
    public void OnSuggestTechnologyButtonClicked()
    {
        suggestedTopicName = "テクノロジー";
        suggestedTopic.gameObject.SetActive(false);
        suggestedTopicText.text = suggestedTopicName;
        isSuggestedTopicDecided = true;
    }

    // --------------------------------------------
    // プレイヤーの操作を受け付けてよいか.
    // 行動の演出中・平日の自動進行中・イベントへの移動中は受け付けない(二重操作で日付が余分に進むのを防ぐ).
    // --------------------------------------------
    bool CanAcceptPlayerAction()
    {
        if (isActionRunning) return false;
        if (gameCalendar.IsAutoProgressing) return false;
        if (gameCalendar.IsEventOccurring) return false;
        return true;
    }

    // --------------------------------------------
    // ボタンを押したときに共通して呼び出される処理.
    // --------------------------------------------
    void CommonEventBefore()
    {
        trainingMenuText.gameObject.SetActive(true);
    }
    void CommonEventAfter()
    {
        // 平日自動進行中かどうかをチェック
        if (gameCalendar.IsAutoProgressing)
        {
            // 平日自動進行中の場合は演出完了を通知するだけ
            gameCalendar.OnWeekdayActionComplete();
        }
        else
        {
            // 通常の操作可能日の場合は次の日へ進む
            gameCalendar.AdvanceToNextDay();
        }

        if (gameCalendar.CurrentDayOfWeek == "日")
        {
            DecideSuggestedTopic();
        }
    }

    public void DecideSuggestedTopic()
    {
        isSuggestedTopicDecided = false;
        suggestedTopic.gameObject.SetActive(true);
    }
}
