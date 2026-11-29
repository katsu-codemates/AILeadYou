using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;

/// <summary>
/// ゲーム内の日付管理を行うクラス
/// ときめきメモリアル風のカレンダーシステム
/// </summary>
public class GameCalendar : MonoBehaviour
{
    #region シングルトン
    public static GameCalendar Instance { get; private set; }

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject);
        }
    }
    #endregion

    [SerializeField] TrainingView trainingView = null;

    [Header("日付表示テキスト")]
    [SerializeField] private TextMeshProUGUI dateText = null;

    #region 定数・設定
    /// <summary>
    /// ゲームの開始年(固定)
    /// </summary>
    private const int GAME_YEAR = 2025;

    /// <summary>
    /// ゲーム開始日の月
    /// </summary>
    private const int START_MONTH = 4;

    /// <summary>
    /// ゲーム開始日の日
    /// </summary>
    private const int START_DAY = 5;
    #endregion

    #region 現在の日付情報
    /// <summary>
    /// 現在の日付
    /// </summary>
    private DateTime currentDate;

    public DateTime CurrentDate => currentDate;
    /// <summary>
    /// 現在の年を取得
    /// </summary>
    public int CurrentYear => currentDate.Year;

    /// <summary>
    /// 現在の月を取得
    /// </summary>
    public int CurrentMonth => currentDate.Month;

    /// <summary>
    /// 現在の日を取得
    /// </summary>
    public int CurrentDay => currentDate.Day;

    /// <summary>
    /// 現在の曜日を取得(日本語)
    /// </summary>
    public string CurrentDayOfWeek => GetJapaneseDayOfWeek(currentDate.DayOfWeek);

    /// <summary>
    /// 現在の日付を文字列で取得(例: "2025年4月5日(土)")
    /// </summary>
    public string CurrentDateString => $"{CurrentMonth}月{CurrentDay}日({CurrentDayOfWeek})";
    #endregion

    #region イベント管理
    /// <summary>
    /// 登録されたイベント情報
    /// キー: "月-日"の形式、値: イベント名
    /// </summary>
    private Dictionary<string, EventData> registeredEvents = new Dictionary<string, EventData>();

    /// <summary>
    /// 現在再生中のイベントシナリオID（シーン遷移後に使用）
    /// </summary>
    public static string CurrentEventScenarioId { get; private set; }

    /// <summary>
    /// 現在の日にイベントが発生中かどうか
    /// </summary>
    private bool isEventOccurring = false;

    /// <summary>
    /// 現在の日にイベントが発生中かどうかを取得
    /// </summary>
    public bool IsEventOccurring => isEventOccurring;
    #endregion

    #region 平日自動進行制御
    // private bool isSuggestedTopicDecided = false;

    /// <summary>
    /// 平日の自動進行中かどうか
    /// </summary>
    private bool isAutoProgressing = false;

    /// <summary>
    /// 平日の演出が完了したかどうか
    /// </summary>
    private bool isWeekdayActionComplete = false;

    /// <summary>
    /// 平日の自動進行中かどうかを取得
    /// </summary>
    public bool IsAutoProgressing => isAutoProgressing;
    #endregion

    #region カレンダー表示
    /// <summary>
    /// カレンダーUIが表示されているかどうか
    /// </summary>
    private bool isCalendarVisible = false;

    /// <summary>
    /// カレンダーの表示状態を取得
    /// </summary>
    public bool IsCalendarVisible => isCalendarVisible;

    #endregion

    #region 初期化
    private void Start()
    {
        
        if (CurrentMonth == 4 && CurrentDay == 5)
        {
            // ゲーム開始日を設定(2025年4月5日)
            currentDate = new DateTime(GAME_YEAR, START_MONTH, START_DAY);
            Debug.Log($"ゲーム開始日: {CurrentDateString}");
            dateText.text = CurrentDateString;
            RegisterEvent(4, 8, "Test", "Test_001");
        }
        else
        {
            // Debug.Log(HasEventOnDate(currentDate) +","+ IsOperableDay(currentDate) + "," + IsJapaneseHoliday(currentDate));
            // StartCoroutine(SkipToNextOperableDayCoroutine());
        }
    }
    #endregion

    #region 日付進行メソッド
    /// <summary>
    /// 次の日へ進む(行動選択ボタンから呼び出される想定)
    /// 土日祝の場合: 次の日へ1日進む
    /// 平日の場合: 次の操作可能日(土日祝)まで自動で進む
    /// </summary>
    public void AdvanceToNextDay()
    {
        // イベント発生中の場合は、イベント終了を待つ
        if (isEventOccurring)
        {
            Debug.LogWarning("イベント発生中のため、日付を進められません");
            return;
        }

        // 次の日へ進む
        currentDate = currentDate.AddDays(1);
        dateText.text = CurrentDateString;
        Debug.Log($"日付が進みました: {CurrentDateString}");

        // 平日の場合、次の操作可能日まで自動で進む
        StartCoroutine(SkipToNextOperableDayCoroutine());
    }

    /// <summary>
    /// 次の操作可能日(土日祝)まで自動でスキップする
    /// 途中でイベントが発生した場合は、その日で停止する
    /// </summary>
    public IEnumerator SkipToNextOperableDayCoroutine()
    {
        // イベントチェック
        if (HasEventOnDate(currentDate))
        {
            // イベントが登録されている場合、イベントを発生させる
            TriggerEvent();
            yield break;
        }

        // 現在の日が操作可能であればスキップしない
        if (IsOperableDay(currentDate) || HasEventOnDate(currentDate))
        {
            yield break;
        }


        // isSuggestedTopicDecided = false;
        // StartCoroutine(trainingView.DecideSuggestedTopic());
        // yield return new WaitUntil(() => isSuggestedTopicDecided);

        // 平日の自動進行開始
        isAutoProgressing = true;

        // 操作可能日またはイベント発生日に到達するまでループ
        while (!IsOperableDay(currentDate) && !HasEventOnDate(currentDate))
        {
            Debug.Log($"平日自動進行中: {CurrentDateString}");

            // TrainingViewからランダムに行動を選択して実行
            trainingView.ExecuteRandomWeekdayAction();

            // 演出完了を待つ
            isWeekdayActionComplete = false;
            yield return new WaitUntil(() => isWeekdayActionComplete);

            // 次の日へ進む
            currentDate = currentDate.AddDays(1);
            Debug.Log($"平日が進みました: {CurrentDateString}");
            dateText.text = CurrentDateString;
        }

        // 平日の自動進行終了
        isAutoProgressing = false;

        // 最終的な日付をログ出力
        if (IsOperableDay(currentDate))
        {
            Debug.Log($"操作可能日に到達: {CurrentDateString}");
        }
        else if (HasEventOnDate(currentDate))
        {
            Debug.Log($"イベント発生日に到達: {CurrentDateString}");
            TriggerEvent();
        }
    }

    /// <summary>
    /// 平日の演出が完了したことを通知する
    /// (TrainingViewから呼び出される想定)
    /// </summary>
    public void OnWeekdayActionComplete()
    {
        isWeekdayActionComplete = true;
        Debug.Log("平日の演出が完了しました");
    }
    #endregion

    // public void OnSuggestedTopicDecided()
    // {
    //     isSuggestedTopicDecided = true;
    // }

    #region イベント制御メソッド
    /// <summary>
    /// 特定の日付にイベントを登録する
    /// </summary>
    /// <param name="month">月(1-12)</param>
    /// <param name="day">日(1-31)</param>
    /// <param name="eventName">イベント名</param>
    /// <param name="scenarioId" >再生するシナリオID</param>
    public void RegisterEvent(int month, int day, string eventName, string scenarioId)
    {
        string key = $"{month}-{day}";

        if (registeredEvents.ContainsKey(key))
        {
            Debug.LogWarning($"{month}月{day}日には既にイベント「{registeredEvents[key]}」が登録されています。上書きします。");
        }

        registeredEvents[key] = new EventData(month, day, eventName, scenarioId);
        Debug.Log($"イベント登録: {month}月{day}日 - {eventName}");
    }

    /// <summary>
    /// 特定の日付のイベントを削除する
    /// </summary>
    /// <param name="month">月(1-12)</param>
    /// <param name="day">日(1-31)</param>
    public void UnregisterEvent(int month, int day)
    {
        string key = $"{month}-{day}";
        
        if (registeredEvents.ContainsKey(key))
        {
            string eventName = registeredEvents[key].eventName;
            registeredEvents.Remove(key);
            Debug.Log($"イベント削除: {month}月{day}日 - {eventName}");
        }
    }

    /// <summary>
    /// イベントを発生させてGameSceneに移動
    /// </summary>
    private async void TriggerEvent()
    {
        EventData eventData = GetEventData(currentDate);
        if (eventData == null)
        {
            Debug.LogError("イベントデータが見つかりません");
            return;
        }

        isEventOccurring = true;
        Debug.Log($"イベント発生：{CurrentDateString} - {eventData.eventName}");
        CurrentEventScenarioId = eventData.scenarioId;


        await trainingView.Scene.ChangeScene("02_Game");
    }

    /// <summary>
    /// 現在のイベントが終了したことを通知する
    /// (イベント終了後、平日の自動進行を再開する)
    /// </summary>
    public void EndEvent()
    {
        isEventOccurring = false;
        CurrentEventScenarioId = null;
        Debug.Log($"イベント終了: {CurrentDateString}");

        // イベント終了後、平日であれば次の操作可能日まで自動で進む
        if (!IsOperableDay(currentDate))
        {
            StartCoroutine(SkipToNextOperableDayCoroutine());
        }
    }

    /// <summary>
    /// 指定した日付にイベントが登録されているかチェック
    /// </summary>
    /// <param name="date">チェックする日付</param>
    /// <returns>イベントが登録されていればtrue</returns>
    private bool HasEventOnDate(DateTime date)
    {
        string key = $"{date.Month}-{date.Day}";
        return registeredEvents.ContainsKey(key);
    }

    /// <summary>
    /// 指定した日付のイベントデータを取得
    /// </summary>
    private EventData GetEventData(DateTime date)
    {
        string key = $"{date.Month}-{date.Day}";
        return registeredEvents.ContainsKey(key) ? registeredEvents[key] : null;
    }

    /// <summary>
    /// 指定した日付のイベント名を取得
    /// </summary>
    /// <param name="date">チェックする日付</param>
    /// <returns>イベント名(なければ空文字)</returns>
    private string GetEventName(DateTime date)
    {
        EventData eventData = GetEventData(date);
        return eventData != null ? eventData.eventName: "";
    }
    #endregion

    #region 操作可能日判定
    /// <summary>
    /// 指定した日付が操作可能日(土日祝)かどうかを判定
    /// </summary>
    /// <param name="date">チェックする日付</param>
    /// <returns>操作可能であればtrue</returns>
    private bool IsOperableDay(DateTime date)
    {
        // 土日は操作可能
        if (date.DayOfWeek == DayOfWeek.Saturday || date.DayOfWeek == DayOfWeek.Sunday)
        {
            return true;
        }

        // 祝日は操作可能
        if (IsJapaneseHoliday(date))
        {
            return true;
        }

        return false;
    }

    /// <summary>
    /// 現在の日が操作可能日かどうかを取得
    /// </summary>
    public bool IsCurrentDayOperable => IsOperableDay(currentDate);
    #endregion

    #region 祝日判定
    /// <summary>
    /// 指定した日付が日本の祝日かどうかを判定
    /// </summary>
    /// <param name="date">チェックする日付</param>
    /// <returns>祝日であればtrue</returns>
    private bool IsJapaneseHoliday(DateTime date)
    {
        int month = date.Month;
        int day = date.Day;
        DayOfWeek dayOfWeek = date.DayOfWeek;

        // 固定祝日
        if (month == 1 && day == 1) return true;  // 元日
        if (month == 2 && day == 11) return true; // 建国記念の日
        if (month == 2 && day == 23) return true; // 天皇誕生日
        if (month == 4 && day == 29) return true; // 昭和の日
        if (month == 5 && day == 3) return true;  // 憲法記念日
        if (month == 5 && day == 4) return true;  // みどりの日
        if (month == 5 && day == 5) return true;  // こどもの日
        if (month == 8 && day == 11) return true; // 山の日
        if (month == 11 && day == 3) return true; // 文化の日
        if (month == 11 && day == 23) return true;// 勤労感謝の日

        // 移動祝日(ハッピーマンデー)
        if (month == 1 && GetNthWeekday(date, DayOfWeek.Monday) == 2) return true; // 成人の日(1月第2月曜)
        if (month == 7 && GetNthWeekday(date, DayOfWeek.Monday) == 3) return true; // 海の日(7月第3月曜)
        if (month == 9 && GetNthWeekday(date, DayOfWeek.Monday) == 3) return true; // 敬老の日(9月第3月曜)
        if (month == 10 && GetNthWeekday(date, DayOfWeek.Monday) == 2) return true;// スポーツの日(10月第2月曜)

        // 春分の日・秋分の日(2025年の場合)
        if (month == 3 && day == 20) return true; // 春分の日(2025年)
        if (month == 9 && day == 23) return true; // 秋分の日(2025年)

        // 振替休日の判定
        if (IsSubstituteHoliday(date)) return true;

        return false;
    }

    /// <summary>
    /// 指定した日付が、その月の何番目の特定曜日かを取得
    /// 例: 2025年1月13日(月) → 2番目の月曜日 → 2を返す
    /// </summary>
    /// <param name="date">チェックする日付</param>
    /// <param name="targetDayOfWeek">対象の曜日</param>
    /// <returns>何番目か(該当しない場合は0)</returns>
    private int GetNthWeekday(DateTime date, DayOfWeek targetDayOfWeek)
    {
        if (date.DayOfWeek != targetDayOfWeek)
        {
            return 0;
        }

        int count = 0;
        for (int day = 1; day <= date.Day; day++)
        {
            DateTime checkDate = new DateTime(date.Year, date.Month, day);
            if (checkDate.DayOfWeek == targetDayOfWeek)
            {
                count++;
            }
        }

        return count;
    }

    /// <summary>
    /// 指定した日付が振替休日かどうかを判定
    /// (祝日が日曜の場合、次の平日が振替休日になる)
    /// </summary>
    /// <param name="date">チェックする日付</param>
    /// <returns>振替休日であればtrue</returns>
    private bool IsSubstituteHoliday(DateTime date)
    {
        // 前日を取得
        DateTime previousDay = date.AddDays(-1);

        // 前日が日曜かつ祝日の場合、この日は振替休日
        if (previousDay.DayOfWeek == DayOfWeek.Sunday && IsJapaneseHoliday(previousDay))
        {
            // ただし、この日自体が祝日の場合は除外
            return !IsJapaneseHoliday(date);
        }

        return false;
    }

    /// <summary>
    /// 祝日名を取得
    /// </summary>
    /// <param name="date">チェックする日付</param>
    /// <returns>祝日名(祝日でなければ空文字)</returns>
    private string GetHolidayName(DateTime date)
    {
        int month = date.Month;
        int day = date.Day;

        if (month == 1 && day == 1) return "元日";
        if (month == 2 && day == 11) return "建国記念の日";
        if (month == 2 && day == 23) return "天皇誕生日";
        if (month == 4 && day == 29) return "昭和の日";
        if (month == 5 && day == 3) return "憲法記念日";
        if (month == 5 && day == 4) return "みどりの日";
        if (month == 5 && day == 5) return "こどもの日";
        if (month == 8 && day == 11) return "山の日";
        if (month == 11 && day == 3) return "文化の日";
        if (month == 11 && day == 23) return "勤労感謝の日";

        if (month == 1 && GetNthWeekday(date, DayOfWeek.Monday) == 2) return "成人の日";
        if (month == 7 && GetNthWeekday(date, DayOfWeek.Monday) == 3) return "海の日";
        if (month == 9 && GetNthWeekday(date, DayOfWeek.Monday) == 3) return "敬老の日";
        if (month == 10 && GetNthWeekday(date, DayOfWeek.Monday) == 2) return "スポーツの日";

        if (month == 3 && day == 20) return "春分の日";
        if (month == 9 && day == 23) return "秋分の日";

        if (IsSubstituteHoliday(date)) return "振替休日";

        return "";
    }
    #endregion

    #region カレンダー表示
    /// <summary>
    /// カレンダーの表示/非表示を切り替える
    /// </summary>
    public void ToggleCalendar()
    {
        isCalendarVisible = !isCalendarVisible;
        
        if (isCalendarVisible)
        {
            ShowCalendar();
        }
        else
        {
            HideCalendar();
        }
    }

    /// <summary>
    /// カレンダーを表示する
    /// </summary>
    private void ShowCalendar()
    {
        Debug.Log("=== カレンダー表示 ===");
        Debug.Log(GetCalendarString());
        Debug.Log("====================");
        
        // TODO: ここにUI表示処理を追加
        // 例: calendarUIPanel.SetActive(true);
    }

    /// <summary>
    /// カレンダーを非表示にする
    /// </summary>
    private void HideCalendar()
    {
        Debug.Log("カレンダーを非表示にしました");
        
        // TODO: ここにUI非表示処理を追加
        // 例: calendarUIPanel.SetActive(false);
    }

    /// <summary>
    /// カレンダーの文字列表現を取得(前後3日、計7日分)
    /// </summary>
    /// <returns>カレンダー文字列</returns>
    public string GetCalendarString()
    {
        string result = "";

        // 前3日、現在、後3日の計7日分を表示
        for (int i = -3; i <= 3; i++)
        {
            DateTime targetDate = currentDate.AddDays(i);
            string dateStr = $"{targetDate.Month}月{targetDate.Day}日({GetJapaneseDayOfWeek(targetDate.DayOfWeek)})";
            
            // 現在の日は★マークを付ける
            if (i == 0)
            {
                dateStr = "★" + dateStr;
            }
            else
            {
                dateStr = "　" + dateStr;
            }

            // 操作可能日(土日祝)は赤色表示(テキストベースなので[赤]と表示)
            if (IsOperableDay(targetDate))
            {
                dateStr += " [赤]";
            }

            // 祝日名を表示
            string holidayName = GetHolidayName(targetDate);
            if (!string.IsNullOrEmpty(holidayName))
            {
                dateStr += $" ({holidayName})";
            }

            // 登録されたイベントを表示
            string eventName = GetEventName(targetDate);
            if (!string.IsNullOrEmpty(eventName))
            {
                dateStr += $" [イベント: {eventName}]";
            }

            result += dateStr + "\n";
        }

        return result;
    }
    #endregion

    #region ユーティリティ
    /// <summary>
    /// 曜日を日本語で取得
    /// </summary>
    /// <param name="dayOfWeek">曜日</param>
    /// <returns>日本語の曜日</returns>
    private string GetJapaneseDayOfWeek(DayOfWeek dayOfWeek)
    {
        switch (dayOfWeek)
        {
            case DayOfWeek.Sunday: return "日";
            case DayOfWeek.Monday: return "月";
            case DayOfWeek.Tuesday: return "火";
            case DayOfWeek.Wednesday: return "水";
            case DayOfWeek.Thursday: return "木";
            case DayOfWeek.Friday: return "金";
            case DayOfWeek.Saturday: return "土";
            default: return "";
        }
    }
    #endregion

    #region セーブ・ロード用

    public void LoadDate(SaveData saveData)
    {
        currentDate = saveData.CurrentDateTime;
        dateText.text = CurrentDateString;
    }
    #endregion

    #region デバッグ用(開発中のテスト用)

    /// <summary>
    /// デバッグ用: キー入力でカレンダー操作
    /// 開発中のテスト用なので、エディタと Development Build でのみ有効
    /// </summary>
#if UNITY_EDITOR || DEVELOPMENT_BUILD
    private void Update()
    {
        // Cキーでカレンダー表示切替
        if (Input.GetKeyDown(KeyCode.C))
        {
            ToggleCalendar();
        }

        // Nキーで次の日へ進む(テスト用)
        if (Input.GetKeyDown(KeyCode.N))
        {
            AdvanceToNextDay();
        }

        // Eキーでイベント発生(テスト用)
        if (Input.GetKeyDown(KeyCode.E))
        {
            TriggerEvent();
        }

        // Xキーでイベント終了(テスト用)
        if (Input.GetKeyDown(KeyCode.X))
        {
            EndEvent();
        }
    }
#endif
    #endregion
}