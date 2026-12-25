using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;
using Cysharp.Threading.Tasks;
using AILeadYou.GameData;

/// <summary>
/// ゲーム内の日付管理を行うクラス
/// ときめきメモリアル風のカレンダーシステム
/// </summary>
public class GameCalendar : MonoBehaviour
{
    #region シングルトン
    /// <summary>
    /// 現在のシーンにあるカレンダー.
    /// TrainingViewと同じGameObjectに付いているため、シーンをまたいでは残らない(03_Trainingを開くたびに作り直される).
    /// 日付などの状態はセーブデータ経由で引き継ぐ.
    /// </summary>
    public static GameCalendar Instance { get; private set; }

    private void Awake()
    {
        // DontDestroyOnLoadはルートのGameObjectにしか効かず、ここはCanvas配下なので使わない.
        // (重複時にDestroy(gameObject)するとTrainingViewごと消えてしまう)
        Instance = this;

        // セーブデータを読み込むまでの仮の日付.
        currentDate = new DateTime(GAME_YEAR, START_MONTH, START_DAY);
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }
    #endregion

    [SerializeField] TrainingView trainingView = null;

    [Header("調整用の数字(休日を無駄にするしきい値など)")]
    [SerializeField] private DateSettings dateSettings = null;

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
    /// 現在再生中のイベントシナリオID（シーン遷移後に使用）
    /// </summary>
    public static string CurrentEventScenarioId { get; private set; }

    /// <summary>
    /// 現在の日にイベントが発生中かどうか
    /// </summary>
    private bool isEventOccurring = false;

    /// <summary>
    /// 最後にイベントを発生させた日付(同じ日のイベントを二重に発生させないため).
    /// セーブデータに保存してシーン遷移後も引き継ぐ.
    /// </summary>
    private DateTime? handledEventDate = null;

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
    /// 日付進行コルーチンが実行中かどうか(二重起動防止用)
    /// </summary>
    private bool isProgressRunning = false;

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
        UpdateDateText();
    }

    /// <summary>
    /// 日付表示の更新
    /// </summary>
    private void UpdateDateText()
    {
        if (dateText != null) dateText.text = CurrentDateString;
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

        // 自動進行中は進めない(ボタン連打などでの二重進行を防ぐ)
        if (isProgressRunning)
        {
            Debug.LogWarning("日付の自動進行中のため、日付を進められません");
            return;
        }

        // 次の日へ進む
        currentDate = currentDate.AddDays(1);
        UpdateDateText();
        Debug.Log($"日付が進みました: {CurrentDateString}");
        // 日付が進んだら自動セーブ.
        trainingView.SaveProgress();

        // 平日の場合、次の操作可能日まで自動で進む
        ResumeProgress();
    }

    /// <summary>
    /// 現在の日付から進行を再開する.
    /// その日にイベントがあれば発生させ、平日なら次の操作可能日まで自動で進む.
    /// (03_Trainingを開いたときと、日付を進めたときに呼ばれる)
    /// </summary>
    public void ResumeProgress()
    {
        if (isProgressRunning) return;
        // StartCoroutineは最初のyieldまで同期的に実行されるので、フラグは先に立てる.
        isProgressRunning = true;
        StartCoroutine(SkipToNextOperableDayCoroutine());
    }

    /// <summary>
    /// 次の操作可能日(土日祝)まで自動でスキップする
    /// 途中でイベントが発生した場合は、その日で停止する
    /// </summary>
    private IEnumerator SkipToNextOperableDayCoroutine()
    {
        // イベントチェック
        if (HasPendingEvent(currentDate))
        {
            // イベントが登録されている場合、イベントを発生させる
            isProgressRunning = false;
            TriggerEvent();
            yield break;
        }

        // スマホ依存度が高いと休日を無駄にする(その日のイベントのあと、デートより先)
        // (TryWasteDay が進行中の印を下ろしてから次へ進めるので、ここでは下ろさない)
        if (TryWasteDay()) yield break;

        // デートの日なら(その日のイベントのあとに)デートのシナリオへ行く
        if (TryTriggerDate())
        {
            isProgressRunning = false;
            yield break;
        }

        // 現在の日が操作可能であればスキップしない
        if (IsOperableDay(currentDate))
        {
            isProgressRunning = false;
            yield break;
        }

        // 平日の自動進行開始
        isAutoProgressing = true;

        // 操作可能日またはイベント発生日に到達するまでループ
        while (!IsOperableDay(currentDate) && !HasPendingEvent(currentDate))
        {
            Debug.Log($"平日自動進行中: {CurrentDateString}");

            // 演出完了フラグは行動を実行する前に下ろす(行動が同期的に完了を通知する場合があるため)
            isWeekdayActionComplete = false;

            // TrainingViewからランダムに行動を選択して実行
            trainingView.ExecuteRandomWeekdayAction();

            // 演出完了を待つ
            yield return new WaitUntil(() => isWeekdayActionComplete);

            // 放課後のイベント(一緒に帰るなど). 当たったらシナリオへ行き、戻ったら次の日へ進む.
            if (TryTriggerAfterSchoolEvent())
            {
                isAutoProgressing = false;
                isProgressRunning = false;
                yield break;
            }

            // 次の日へ進む
            currentDate = currentDate.AddDays(1);
            Debug.Log($"平日が進みました: {CurrentDateString}");
            UpdateDateText();
            // 日付が進んだら自動セーブ.
            trainingView.SaveProgress();
        }

        // 平日の自動進行終了
        isAutoProgressing = false;
        isProgressRunning = false;

        // 最終的な日付をログ出力
        if (HasPendingEvent(currentDate))
        {
            Debug.Log($"イベント発生日に到達: {CurrentDateString}");
            TriggerEvent();
        }
        else if (TryWasteDay())
        {
            // ログは TryWasteDay が出す(知らせだけのときは、もう次の日へ進んでいる)
        }
        else if (TryTriggerDate())
        {
            Debug.Log($"デートの日に到達: {CurrentDateString}");
        }
        else
        {
            Debug.Log($"操作可能日に到達: {CurrentDateString}");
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
    /// 放課後(AfterSchool)のイベントを選び、あればシナリオへ行く.
    /// その日に Day のイベントが起きていたら選ばない(1日1本まで).
    /// </summary>
    /// <returns>シナリオへ行くなら true</returns>
    private bool TryTriggerAfterSchoolEvent()
    {
        if (handledEventDate == currentDate.Date) return false;
        var gameEvent = EventSelector.Select(GameSession.Events, GameSession.Current, EventTiming.AfterSchool, ContextFor(currentDate));
        if (gameEvent == null) return false;
        StartDayEndingEvent(gameEvent);
        return true;
    }

    /// <summary>
    /// 外出先で起きるイベント(Outing)を選び、あればシナリオへ行く(TrainingViewの外出ボタンから呼ぶ).
    /// パラメータを上げたあとに呼ぶ. シナリオから戻ると次の日へ進む.
    /// </summary>
    /// <returns>シナリオへ行くなら true(このときは日付を進めない)</returns>
    public bool TryTriggerOutingEvent(PlaceId place)
    {
        if (isEventOccurring || isProgressRunning) return false;
        var gameEvent = EventSelector.Select(GameSession.Events, GameSession.Current, EventTiming.Outing, ContextFor(currentDate, place));
        if (gameEvent == null) return false;
        StartDayEndingEvent(gameEvent);
        return true;
    }

    /// <summary>
    /// その日の行動のあとに起きるイベント(放課後・外出)のシナリオへ行く.
    /// 「今日の行動は終わった」と記録しておき、育成画面に戻ったら次の日へ進む(TrainingView.OnViewOpened).
    /// </summary>
    private void StartDayEndingEvent(GameEvent gameEvent)
    {
        isEventOccurring = true;
        GameSession.Current.DayDoneDate = currentDate.Date;
        Debug.Log($"イベント発生({gameEvent.Timing})：{CurrentDateString} - {gameEvent.ScenarioId}");
        CurrentEventScenarioId = gameEvent.ScenarioId;
        trainingView.Scene.ChangeScene("02_Game").Forget();
    }

    /// <summary>
    /// 今日がデートの日なら、デートのイベント(タイミング Date, 相手 = 予約した相手)を選んでシナリオへ行く.
    /// 予約はここで消す(シナリオから戻ると次の日へ進む). デートのイベントがなければ警告を出して予約を消す.
    /// 予約の日を過ぎていたら(セーブのやり直しなど)予約を消す.
    /// </summary>
    /// <returns>シナリオへ行くなら true</returns>
    private bool TryTriggerDate()
    {
        var state = GameSession.Current;
        if (!state.HasDateReservation) return false;

        var reserved = state.DateReservedDate.Value.Date;
        var heroine = state.DateHeroine.Value;
        if (reserved < currentDate.Date)
        {
            Debug.LogWarning($"{reserved:M/d} の {heroine} とのデートの予約を過ぎていたため、取り消しました");
            state.ClearDateReservation();
            return false;
        }
        if (reserved != currentDate.Date) return false;

        state.ClearDateReservation();
        var context = ContextFor(currentDate);
        context.Heroine = heroine;
        var gameEvent = EventSelector.Select(GameSession.Events, state, EventTiming.Date, context);
        if (gameEvent == null)
        {
            Debug.LogWarning($"{heroine} とのデートのイベント(タイミング Date)で今日起きるものがないため、デートを取り消しました");
            return false;
        }
        StartDayEndingEvent(gameEvent);
        return true;
    }

    /// <summary>
    /// 休日にスマホ依存度がしきい値を超えていたら、超えた分の確率でその日を無駄にする(くじは日付で決まる).
    /// デートの約束がある日はすっぽかし(タイミング NoShow, 相手 = 約束の相手)、ない日はタイミング Wasted のシナリオを流す.
    /// シナリオがなければ1行の知らせだけ出して次の日へ進む. どちらでもスマホ依存度を設定の量だけ変える.
    /// </summary>
    /// <returns>無駄にしたなら true(シナリオへ行くか、次の日へ進んでいる)</returns>
    private bool TryWasteDay()
    {
        if (!IsOperableDay(currentDate)) return false;
        if (dateSettings == null)
        {
            Debug.LogError("GameCalendar に DateSettings が設定されていないため、休日を無駄にする判定をしません");
            return false;
        }
        if (!AddictionRule.ShouldWaste(trainingView.Addiction, dateSettings.wasteThreshold, dateSettings.wasteRatePerPoint, currentDate))
            return false;

        var state = GameSession.Current;
        var context = ContextFor(currentDate);
        GameEvent gameEvent = null;
        if (state.HasDateReservation && state.DateReservedDate.Value.Date == currentDate.Date)
        {
            var heroine = state.DateHeroine.Value;
            state.ClearDateReservation();
            context.Heroine = heroine;
            gameEvent = EventSelector.Select(GameSession.Events, state, EventTiming.NoShow, context);
            context.Heroine = null;
            if (gameEvent == null)
                Debug.LogWarning($"{heroine} とのデートをすっぽかしたときのイベント(タイミング NoShow)で今日起きるものがないため、Wasted のイベントにします");
        }
        if (gameEvent == null)
            gameEvent = EventSelector.Select(GameSession.Events, state, EventTiming.Wasted, context);

        Debug.Log($"スマホ依存度 {trainingView.Addiction} のため休日を無駄にしました: {CurrentDateString}");
        // 次の日へ進める(AdvanceToNextDay)前に、進行中の印を下ろしておく.
        isProgressRunning = false;
        trainingView.ChangeAddiction(dateSettings.addictionAfterWaste);
        if (gameEvent == null)
        {
            trainingView.ShowWastedDay();
        }
        else
        {
            // シナリオへ行く前に、変えたスマホ依存度と予約の取り消しをセーブしておく.
            trainingView.SaveProgress();
            StartDayEndingEvent(gameEvent);
        }
        return true;
    }

    /// <summary>その日が土日祝か(シーンにカレンダーがないとき用. 02_Game の話題提供など).</summary>
    public static bool IsHolidayDate(DateTime date) => IsOperableDay(date);

    /// <summary>その日が祝日(振替休日を含む)か.</summary>
    public static bool IsPublicHolidayDate(DateTime date) => IsJapaneseHoliday(date);

    /// <summary>その日が土日祝か(デートの予約日を決めるのに使う).</summary>
    public bool IsHoliday(DateTime date) => IsOperableDay(date);

    /// <summary>今日の行動はもう終わっているか(放課後・外出のイベントから戻ったところ).</summary>
    public bool IsTodayDone => GameSession.Current.DayDoneDate.HasValue && GameSession.Current.DayDoneDate.Value.Date == currentDate.Date;

    /// <summary>イベントを選ぶときの「いつ・どこで」.</summary>
    private EventContext ContextFor(DateTime date, PlaceId? place = null)
    {
        return new EventContext
        {
            Date = date,
            IsHoliday = IsOperableDay(date),
            IsPublicHoliday = IsJapaneseHoliday(date),
            Place = place,
        };
    }

    /// <summary>
    /// イベントを発生させてGameSceneに移動
    /// </summary>
    private void TriggerEvent()
    {
        GameEvent gameEvent = FindEvent(currentDate);
        if (gameEvent == null)
        {
            Debug.LogError($"{CurrentDateString} に起きるイベントがありません");
            return;
        }

        isEventOccurring = true;
        // 先に「この日のイベントは処理済み」にしておく(シーン遷移時のセーブに含めるため)
        handledEventDate = currentDate.Date;
        Debug.Log($"イベント発生：{CurrentDateString} - {gameEvent.ScenarioId}");
        CurrentEventScenarioId = gameEvent.ScenarioId;

        trainingView.Scene.ChangeScene("02_Game").Forget();
    }

    /// <summary>
    /// イベントのシナリオが終わったことを記録する(02_Gameから呼ぶ).
    /// 03_Trainingに戻ると、TrainingViewが ResumeProgress() で進行を再開する.
    /// </summary>
    public static void ClearCurrentEvent()
    {
        CurrentEventScenarioId = null;
    }

    /// <summary>
    /// 現在のイベントを終了扱いにして進行を再開する(デバッグ用)
    /// </summary>
    public void EndEvent()
    {
        isEventOccurring = false;
        ClearCurrentEvent();
        Debug.Log($"イベント終了: {CurrentDateString}");
        ResumeProgress();
    }

    /// <summary>
    /// 指定した日付に、まだ発生していないイベントがあるかチェック
    /// </summary>
    private bool HasPendingEvent(DateTime date)
    {
        return handledEventDate != date.Date && FindEvent(date) != null;
    }

    /// <summary>
    /// その日になったとき(タイミング Day)に起きるイベントを、イベント表とゲームの状態から選ぶ(なければ null).
    /// 確率のくじは日付で決まるので、同じ日なら何度呼んでも同じ結果になる.
    /// </summary>
    private GameEvent FindEvent(DateTime date)
    {
        return EventSelector.Select(GameSession.Events, GameSession.Current, EventTiming.Day, ContextFor(date));
    }

    /// <summary>
    /// 指定した日付のイベント名(シナリオID)を取得(なければ空文字)
    /// </summary>
    private string GetEventName(DateTime date)
    {
        GameEvent gameEvent = FindEvent(date);
        return gameEvent != null ? gameEvent.ScenarioId : "";
    }
    #endregion

    #region 操作可能日判定
    /// <summary>
    /// 指定した日付が操作可能日(土日祝)かどうかを判定
    /// </summary>
    /// <param name="date">チェックする日付</param>
    /// <returns>操作可能であればtrue</returns>
    private static bool IsOperableDay(DateTime date)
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
    private static bool IsJapaneseHoliday(DateTime date)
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
    private static int GetNthWeekday(DateTime date, DayOfWeek targetDayOfWeek)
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
    private static bool IsSubstituteHoliday(DateTime date)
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

    public void LoadDate(GameState state)
    {
        currentDate = state.CurrentDate;
        handledEventDate = state.HandledEventDate;
        UpdateDateText();
    }

    public void SaveDate(GameState state)
    {
        state.CurrentDate = currentDate;
        state.HandledEventDate = handledEventDate;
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