using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using AILeadYou.Csv;
using AILeadYou.GameData;
using UnityEngine;

/// <summary>
/// 遊んでいる最中のゲームの状態(GameState)を持ち、セーブファイルと読み書きする.
/// static なのでシーンをまたいでも残る. 最初に Current を使ったときにセーブファイルから読む.
///
/// 自動セーブのタイミング: 日付が進んだとき・シナリオが終わったとき・育成画面を出るとき.
/// </summary>
public static class GameSession
{
    /// <summary>フラグ一覧のCSV(Resources以下). 「AILeadYou > ExcelをCSVに書き出す」で作る.</summary>
    public const string FlagListResource = "GameData/Flags";

    /// <summary>イベント表のCSV(Resources以下). 「AILeadYou > ExcelをCSVに書き出す」で作る.</summary>
    public const string EventTableResource = "GameData/Events";

    /// <summary>デートの設定のCSV(Resources以下). 「AILeadYou > ExcelをCSVに書き出す」で作る.</summary>
    public const string DateSettingResource = "GameData/Dates";

    /// <summary>デートの会話のCSV(Resources以下). 「AILeadYou > ExcelをCSVに書き出す」で作る.</summary>
    public const string DateTalkResource = "GameData/DateTalks";

    /// <summary>話題シートのCSV(Resources以下). 「AILeadYou > ExcelをCSVに書き出す」で作る.</summary>
    public const string TopicResource = "GameData/Topics";

    static GameState current;
    static FlagList flagList;
    static EventTable eventTable;
    static DateTable dateTable;
    static EventTable topicTable;

    /// <summary>
    /// 再生開始時に読み直す(エディタで「ドメインのリロード」を切っていても前回の状態が残らないように).
    /// </summary>
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetOnPlay()
    {
        current = null;
        flagList = null;
        eventTable = null;
        dateTable = null;
        topicTable = null;
    }

    static string FolderPath => Path.Combine(Application.persistentDataPath, "savedata");
    static string FilePath => Path.Combine(FolderPath, "savedata.json");

    /// <summary>今のゲームの状態.</summary>
    public static GameState Current
    {
        get
        {
            if (current == null) Load();
            return current;
        }
    }

    /// <summary>使ってよいフラグの一覧(CSVがなければ空).</summary>
    public static FlagList FlagList
    {
        get
        {
            if (flagList == null) flagList = LoadFlagList();
            return flagList;
        }
    }

    /// <summary>イベント表(CSVがなければ空).</summary>
    public static EventTable Events
    {
        get
        {
            if (eventTable == null) eventTable = LoadEventTable();
            return eventTable;
        }
    }

    /// <summary>デートの表(CSVがなければ空 = 誰も誘えない).</summary>
    public static DateTable Dates
    {
        get
        {
            if (dateTable == null) dateTable = LoadDateTable();
            return dateTable;
        }
    }

    /// <summary>話題提供で呼ぶシナリオの表(CSVがなければ空 = 話題のシナリオは流れない).</summary>
    public static EventTable Topics
    {
        get
        {
            if (topicTable == null) topicTable = LoadTopicTable();
            return topicTable;
        }
    }

    /// <summary>セーブファイルから読み直す. ファイルがなければ新しいゲームの状態にする.</summary>
    public static void Load()
    {
        if (!File.Exists(FilePath))
        {
            Debug.Log("セーブデータがないため、新しいゲームを始めます");
            current = new GameState();
            return;
        }

        try
        {
            string json = File.ReadAllText(FilePath, Encoding.UTF8);
            var data = JsonUtility.FromJson<SaveData>(json);
            var warnings = new List<string>();
            current = GameState.FromSaveData(data, warnings);
            foreach (var w in warnings) Debug.LogWarning("セーブデータ: " + w);
            Debug.Log($"セーブデータを読み込みました: {GameState.FormatDate(current.CurrentDate)}");
        }
        catch (Exception e)
        {
            // 壊れたファイルは上書きしないように残しておく.
            string broken = FilePath + ".broken";
            Debug.LogError($"セーブデータを読めませんでした({e.Message})。新しいゲームを始め、元のファイルを {broken} に残します。");
            try { File.Copy(FilePath, broken, true); } catch (Exception) { }
            current = new GameState();
        }
    }

    /// <summary>今の状態をセーブファイルに書く.</summary>
    public static void Save()
    {
        if (current == null) return;
        try
        {
            Directory.CreateDirectory(FolderPath);
            string json = JsonUtility.ToJson(current.ToSaveData(), true);
            // 書き込み中に落ちても元のファイルが壊れないよう、一時ファイルに書いてから置き換える.
            string temp = FilePath + ".tmp";
            File.WriteAllText(temp, json, new UTF8Encoding(false));
            if (File.Exists(FilePath)) File.Delete(FilePath);
            File.Move(temp, FilePath);
        }
        catch (Exception e)
        {
            Debug.LogError($"セーブに失敗しました: {e.Message}");
        }
    }

    /// <summary>
    /// フラグを立てる(on = false で下ろす).
    /// 名前が決まりに合わなければエラーにして無視し、一覧にない名前は警告を出す(誤字の発見用).
    /// </summary>
    public static void SetFlag(string name, bool on = true)
    {
        var error = FlagName.GetError(name);
        if (error != null)
        {
            Debug.LogError(error);
            return;
        }
        if (FlagList.Names.Count > 0 && !FlagList.Contains(name))
        {
            Debug.LogWarning($"フラグ「{name}」はフラグ一覧(ゲームデータ.xlsx の「フラグ」シート)にありません。誤字かもしれません。");
        }
        Current.SetFlag(name, on);
    }

    static FlagList LoadFlagList()
    {
        var asset = Resources.Load<TextAsset>(FlagListResource);
        if (asset == null)
        {
            Debug.LogWarning($"フラグ一覧 Resources/{FlagListResource}.csv がありません。フラグ名の確認をしません。");
            return new FlagList();
        }
        var errors = new List<string>();
        var list = FlagList.Parse(CsvParser.Parse(asset.text), errors);
        foreach (var e in errors) Debug.LogError("フラグ一覧: " + e);
        return list;
    }

    static EventTable LoadEventTable()
    {
        var asset = Resources.Load<TextAsset>(EventTableResource);
        if (asset == null)
        {
            Debug.LogWarning($"イベント表 Resources/{EventTableResource}.csv がありません。イベントは起きません。");
            return new EventTable();
        }
        // シナリオIDやフラグ名の確認は書き出しのときに済ませてある.
        var errors = new List<string>();
        var table = EventTable.Parse(CsvParser.Parse(asset.text), errors);
        foreach (var e in errors) Debug.LogError("イベント表: " + e);
        return table;
    }

    static DateTable LoadDateTable()
    {
        var settings = Resources.Load<TextAsset>(DateSettingResource);
        var talks = Resources.Load<TextAsset>(DateTalkResource);
        if (settings == null || talks == null)
        {
            Debug.LogWarning($"デートの表 Resources/{DateSettingResource}.csv か Resources/{DateTalkResource}.csv がありません。デートには誘えません。");
            return new DateTable();
        }
        var errors = new List<string>();
        var table = DateTable.Parse(CsvParser.Parse(settings.text), CsvParser.Parse(talks.text), errors);
        foreach (var e in errors) Debug.LogError("デートの表: " + e);
        return table;
    }

    static EventTable LoadTopicTable()
    {
        var asset = Resources.Load<TextAsset>(TopicResource);
        if (asset == null)
        {
            Debug.LogWarning($"話題の表 Resources/{TopicResource}.csv がありません。話題提供でシナリオは流れません。");
            return EventTable.ParseTopics(new List<string[]> { new[] { EventTable.ColScenarioId, EventTable.ColTopic } }, null);
        }
        var errors = new List<string>();
        var table = EventTable.ParseTopics(CsvParser.Parse(asset.text), errors);
        foreach (var e in errors) Debug.LogError("話題の表: " + e);
        return table;
    }
}
