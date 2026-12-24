using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using AILeadYou.Csv;
using AILeadYou.GameData;
using UnityEditor;
using UnityEngine;

/// <summary>
/// ScenarioData/ のExcelブックをCSVに書き出すメニュー.
///
/// ■ シナリオのブック(ゲームデータ.xlsx 以外の *.xlsx)
///   各シートを Assets/AppMain/Resources/Scenarios/&lt;シート名&gt;.csv に書き出す.
///   ・シート名がシナリオIDになる(決まりは ScenarioId を参照)
///   ・ブックから消えたシナリオのCSVは削除する(書き出し先はこのメニュー専用)
///   ・命令(Choice/Option/EndChoice, If/Else/EndIf, Flag/Unflag/Param, Next/End)の書き間違い、
///     Nextのシナリオ・フラグ名・パラメータ名がないものはエラーにする(ScenarioScript を参照)
///
/// ■ ゲームデータ.xlsx
///   「フラグ」シート → Assets/AppMain/Resources/GameData/Flags.csv (使ってよいフラグの一覧)
///   「イベント」シート → Assets/AppMain/Resources/GameData/Events.csv (イベント表)
///   「デート」シート → Assets/AppMain/Resources/GameData/Dates.csv (ヒロインごとの解禁フラグと成功率など)
///   「デートの会話」シート → Assets/AppMain/Resources/GameData/DateTalks.csv (誘い文・返事)
///   「話題」シート → Assets/AppMain/Resources/GameData/Topics.csv (話題提供で呼ぶシナリオ)
///   シナリオの TopicChoice ごとに、4つの話題それぞれで呼べる行(相手が同じか空)がなければエラーにする.
///   イベント表やデートの表に書いたシナリオID・フラグ名・パラメータ名がなければエラーにする.
///
/// どちらも、シート名が # で始まるシートは書き出さない(メモ・下書き用).
/// 決まりに合わないシートや重複が1つでもあれば、何も書き換えずにエラーを出す.
/// </summary>
public static class ScenarioExporter
{
    /// <summary>ブックを置くフォルダ(プロジェクトのルートからの相対パス). Assetsの外なのでビルドには入らない.</summary>
    public const string WorkbookFolder = "ScenarioData";

    /// <summary>シナリオ以外のデータ(フラグ一覧、今後はイベント表も)を入れるブック.</summary>
    public const string GameDataWorkbook = "ゲームデータ.xlsx";

    /// <summary>ゲームデータ.xlsx のフラグ一覧のシート名.</summary>
    public const string FlagSheet = "フラグ";

    /// <summary>ゲームデータ.xlsx のイベント表のシート名.</summary>
    public const string EventSheet = "イベント";

    /// <summary>ゲームデータ.xlsx のデートの設定のシート名.</summary>
    public const string DateSheet = "デート";

    /// <summary>ゲームデータ.xlsx のデートの会話のシート名.</summary>
    public const string DateTalkSheet = "デートの会話";

    /// <summary>ゲームデータ.xlsx の話題提供のシート名.</summary>
    public const string TopicSheet = "話題";

    /// <summary>シナリオCSVの書き出し先.</summary>
    public const string OutputFolder = "Assets/AppMain/Resources/" + ScenarioLoader.ResourcesFolder;

    /// <summary>フラグ一覧CSVの書き出し先.</summary>
    public const string FlagListOutput = "Assets/AppMain/Resources/" + GameSession.FlagListResource + ".csv";

    /// <summary>イベント表CSVの書き出し先.</summary>
    public const string EventTableOutput = "Assets/AppMain/Resources/" + GameSession.EventTableResource + ".csv";

    /// <summary>デートの設定CSVの書き出し先.</summary>
    public const string DateSettingOutput = "Assets/AppMain/Resources/" + GameSession.DateSettingResource + ".csv";

    /// <summary>デートの会話CSVの書き出し先.</summary>
    public const string DateTalkOutput = "Assets/AppMain/Resources/" + GameSession.DateTalkResource + ".csv";

    /// <summary>話題シートCSVの書き出し先.</summary>
    public const string TopicOutput = "Assets/AppMain/Resources/" + GameSession.TopicResource + ".csv";

    static readonly UTF8Encoding Utf8NoBom = new UTF8Encoding(false);

    [MenuItem("AILeadYou/ExcelをCSVに書き出す")]
    public static void ExportMenu()
    {
        var result = Export();
        if (result.Errors.Count > 0)
        {
            var message = string.Join("\n", result.Errors);
            Debug.LogError("CSVの書き出しを中止しました。\n" + message);
            EditorUtility.DisplayDialog("CSVの書き出し", "エラーがあるため書き出しませんでした。\n\n" + message, "OK");
            return;
        }

        var summary = $"シナリオ{result.Written.Count}件" +
                      (result.FlagCount >= 0 ? $"、フラグ{result.FlagCount}個" : "") +
                      (result.EventCount >= 0 ? $"、イベント{result.EventCount}件" : "") +
                      (result.DateTalkCount >= 0 ? $"、デートの会話{result.DateTalkCount}件" : "") +
                      (result.TopicCount >= 0 ? $"、話題のシナリオ{result.TopicCount}件" : "") +
                      "を書き出しました" +
                      (result.Deleted.Count > 0 ? $"、シナリオ{result.Deleted.Count}件を削除しました" : "") +
                      (result.Skipped.Count > 0 ? $"(# で始まる {result.Skipped.Count}シートは対象外)" : "");
        Debug.Log("CSVの書き出し: " + summary + "\n" +
                  string.Join("\n", result.Written.Select(id => "  " + id)) +
                  (result.Deleted.Count > 0 ? "\n削除: " + string.Join(", ", result.Deleted) : ""));
        EditorUtility.DisplayDialog("CSVの書き出し", summary + "。", "OK");
    }

    public class ExportResult
    {
        public List<string> Written = new List<string>();
        public List<string> Deleted = new List<string>();
        public List<string> Skipped = new List<string>();
        public List<string> Errors = new List<string>();
        /// <summary>書き出したフラグの数(ゲームデータ.xlsx がなければ -1).</summary>
        public int FlagCount = -1;
        /// <summary>書き出したイベントの数(ゲームデータ.xlsx がなければ -1).</summary>
        public int EventCount = -1;
        /// <summary>書き出したデートの会話の数(ゲームデータ.xlsx がなければ -1).</summary>
        public int DateTalkCount = -1;
        /// <summary>書き出した話題シートの行の数(ゲームデータ.xlsx がなければ -1).</summary>
        public int TopicCount = -1;
    }

    public static ExportResult Export()
    {
        var result = new ExportResult();
        string projectRoot = Path.GetDirectoryName(Application.dataPath);
        string workbookDir = Path.Combine(projectRoot, WorkbookFolder);

        if (!Directory.Exists(workbookDir))
        {
            result.Errors.Add($"フォルダ {WorkbookFolder}/ がありません。プロジェクトのルート(Assetsと同じ階層)に作り、.xlsxを置いてください。");
            return result;
        }

        // Excelが開いている間にできる一時ファイル(~$で始まる)は除く.
        var workbooks = Directory.GetFiles(workbookDir, "*.xlsx")
            .Where(p => !Path.GetFileName(p).StartsWith("~$"))
            .OrderBy(p => p, StringComparer.Ordinal)
            .ToList();

        // macOSではファイル名の濁点が分かれていることがあるので、そろえてから比べる.
        string gameDataPath = workbooks.FirstOrDefault(p =>
            Path.GetFileName(p).Normalize(NormalizationForm.FormC) == GameDataWorkbook.Normalize(NormalizationForm.FormC));
        var scenarioWorkbooks = workbooks.Where(p => p != gameDataPath).ToList();

        if (scenarioWorkbooks.Count == 0)
        {
            result.Errors.Add($"{WorkbookFolder}/ にシナリオの .xlsx がありません。");
            return result;
        }

        // まず全部読んで確かめてから書き出す.
        var scenarios = ReadScenarios(scenarioWorkbooks, result);
        var gameData = gameDataPath != null ? ReadGameData(gameDataPath, scenarios.Keys, result) : default;
        CheckScenarioCommands(scenarios, gameData.flags, gameData.topics, result);

        if (result.Errors.Count > 0) return result;

        WriteScenarios(projectRoot, scenarios, result);
        if (gameData.flags != null)
        {
            WriteIfChanged(Path.Combine(projectRoot, FlagListOutput), CsvWriter.Write(gameData.flags.ToRows()));
            result.FlagCount = gameData.flags.Names.Count;
        }
        if (gameData.events != null)
        {
            WriteIfChanged(Path.Combine(projectRoot, EventTableOutput), CsvWriter.Write(gameData.events.ToRows()));
            result.EventCount = gameData.events.Events.Count;
        }
        if (gameData.dates != null)
        {
            WriteIfChanged(Path.Combine(projectRoot, DateSettingOutput), CsvWriter.Write(gameData.dates.SettingsToRows()));
            WriteIfChanged(Path.Combine(projectRoot, DateTalkOutput), CsvWriter.Write(gameData.dates.TalksToRows()));
            result.DateTalkCount = gameData.dates.Talks.Count;
        }
        if (gameData.topics != null)
        {
            WriteIfChanged(Path.Combine(projectRoot, TopicOutput), CsvWriter.Write(gameData.topics.ToRows()));
            result.TopicCount = gameData.topics.Events.Count;
        }

        AssetDatabase.Refresh();
        return result;
    }

    // ------------------------------------------------------------------
    // シナリオ
    // ------------------------------------------------------------------

    /// <summary>シナリオID → (ブック名, 行).</summary>
    static Dictionary<string, (string workbook, List<string[]> rows)> ReadScenarios(List<string> workbooks, ExportResult result)
    {
        var scenarios = new Dictionary<string, (string workbook, List<string[]> rows)>(StringComparer.OrdinalIgnoreCase);
        foreach (var path in workbooks)
        {
            string workbookName = Path.GetFileName(path);
            var sheets = ReadWorkbook(path, result);
            if (sheets == null) continue;

            foreach (var sheet in sheets)
            {
                if (ScenarioId.IsIgnoredSheet(sheet.Name))
                {
                    result.Skipped.Add(sheet.Name);
                    continue;
                }

                var idError = ScenarioId.GetError(sheet.Name);
                if (idError != null)
                {
                    result.Errors.Add($"{workbookName} のシート: {idError}(書き出さないシートは名前を # で始めてください)");
                    continue;
                }

                // Windowsではファイル名の大文字小文字を区別しないので、大文字小文字違いも重複とみなす.
                if (scenarios.TryGetValue(sheet.Name, out var existing))
                {
                    result.Errors.Add($"シナリオID「{sheet.Name}」が重複しています({existing.workbook} と {workbookName})");
                    continue;
                }

                scenarios[sheet.Name] = (workbookName, sheet.Rows);
            }
        }
        return scenarios;
    }

    /// <summary>
    /// シナリオの命令を確かめる. フラグ一覧(ゲームデータ.xlsx)がなければフラグ名の確認はしない.
    /// </summary>
    static void CheckScenarioCommands(Dictionary<string, (string workbook, List<string[]> rows)> scenarios, FlagList flags,
                                      EventTable topics, ExportResult result)
    {
        // シナリオIDは大文字小文字まで一致したものだけを「ある」とみなす(Resources.Loadの結果が環境で変わらないように).
        var knownIds = new HashSet<string>(scenarios.Keys, StringComparer.Ordinal);
        foreach (var kv in scenarios.OrderBy(kv => kv.Key, StringComparer.Ordinal))
        {
            var errors = new List<string>();
            var script = ScenarioScript.Parse(kv.Value.rows, errors, knownIds, flags);
            foreach (var e in errors) result.Errors.Add($"{kv.Value.workbook}「{kv.Key}」シート {e}");

            // 話題提供: 4つの話題それぞれに呼べるシナリオがあるか(ゲームデータ.xlsx の「話題」シート).
            if (errors.Count == 0 && topics != null)
            {
                var coverage = new List<string>();
                TopicSelector.CheckCoverage(kv.Key, script, topics, coverage);
                foreach (var e in coverage) result.Errors.Add($"{kv.Value.workbook}「{kv.Key}」シート {e.Substring(kv.Key.Length + 1)}");
            }
        }
    }

    static void WriteScenarios(string projectRoot, Dictionary<string, (string workbook, List<string[]> rows)> scenarios, ExportResult result)
    {
        string outputDir = Path.Combine(projectRoot, OutputFolder);
        Directory.CreateDirectory(outputDir);

        // ブックから消えたシナリオのCSVを消す.
        // 大文字小文字だけ変えたシートも、古い名前のファイルを消してから書き直す(Windowsは区別しないため).
        foreach (var csvPath in Directory.GetFiles(outputDir, "*.csv"))
        {
            string id = Path.GetFileNameWithoutExtension(csvPath);
            if (scenarios.Keys.Contains(id, StringComparer.Ordinal)) continue;

            string assetPath = OutputFolder + "/" + Path.GetFileName(csvPath);
            if (!AssetDatabase.DeleteAsset(assetPath))
            {
                File.Delete(csvPath);
                if (File.Exists(csvPath + ".meta")) File.Delete(csvPath + ".meta");
            }
            if (!scenarios.ContainsKey(id)) result.Deleted.Add(id);
        }

        foreach (var kv in scenarios.OrderBy(kv => kv.Key, StringComparer.Ordinal))
        {
            WriteIfChanged(Path.Combine(outputDir, kv.Key + ".csv"), CsvWriter.Write(kv.Value.rows));
            result.Written.Add(kv.Key);
        }
    }

    // ------------------------------------------------------------------
    // ゲームデータ.xlsx
    // ------------------------------------------------------------------

    static (FlagList flags, EventTable events, DateTable dates, EventTable topics) ReadGameData(string path, ICollection<string> scenarioIds, ExportResult result)
    {
        var sheets = ReadWorkbook(path, result);
        if (sheets == null) return default;

        XlsxReader.Sheet flagSheet = null, eventSheet = null, dateSheet = null, dateTalkSheet = null, topicSheet = null;
        foreach (var sheet in sheets)
        {
            if (ScenarioId.IsIgnoredSheet(sheet.Name))
            {
                result.Skipped.Add(sheet.Name);
                continue;
            }
            if (sheet.Name == FlagSheet) flagSheet = sheet;
            else if (sheet.Name == EventSheet) eventSheet = sheet;
            else if (sheet.Name == DateSheet) dateSheet = sheet;
            else if (sheet.Name == DateTalkSheet) dateTalkSheet = sheet;
            else if (sheet.Name == TopicSheet) topicSheet = sheet;
            else result.Errors.Add($"{GameDataWorkbook} の「{sheet.Name}」シートは使い道が決まっていません" +
                                   $"(使えるシート: {FlagSheet}, {EventSheet}, {DateSheet}, {DateTalkSheet}, {TopicSheet}。メモなら名前を # で始めてください)");
        }

        if (flagSheet == null) result.Errors.Add($"{GameDataWorkbook} に「{FlagSheet}」シートがありません");
        if (eventSheet == null) result.Errors.Add($"{GameDataWorkbook} に「{EventSheet}」シートがありません");
        if (dateSheet == null) result.Errors.Add($"{GameDataWorkbook} に「{DateSheet}」シートがありません");
        if (dateTalkSheet == null) result.Errors.Add($"{GameDataWorkbook} に「{DateTalkSheet}」シートがありません");
        if (topicSheet == null) result.Errors.Add($"{GameDataWorkbook} に「{TopicSheet}」シートがありません");
        if (flagSheet == null || eventSheet == null || dateSheet == null || dateTalkSheet == null || topicSheet == null) return default;

        // イベント表のフラグ名はフラグ一覧で確かめるので、フラグ一覧を先に読む.
        var errors = new List<string>();
        var flags = FlagList.Parse(flagSheet.Rows, errors);
        foreach (var e in errors) result.Errors.Add($"{GameDataWorkbook}「{FlagSheet}」シート {e}");

        errors.Clear();
        // シナリオIDは大文字小文字まで一致したものだけを「ある」とみなす(Resources.Loadの結果が環境で変わらないように).
        var knownIds = new HashSet<string>(scenarioIds, StringComparer.Ordinal);
        var events = EventTable.Parse(eventSheet.Rows, errors, knownIds, flags);
        foreach (var e in errors) result.Errors.Add($"{GameDataWorkbook}「{EventSheet}」シート {e}");

        errors.Clear();
        var dates = DateTable.Parse(dateSheet.Rows, dateTalkSheet.Rows, errors, knownIds, flags, DateSheet, DateTalkSheet);
        foreach (var e in errors) result.Errors.Add($"{GameDataWorkbook}{e}");

        // 誘えるヒロインには、当日に流すデートのイベント(タイミング Date, 相手 そのヒロイン)が要る.
        foreach (var s in dates.Settings)
        {
            if (!events.Events.Any(ev => ev.Timing == EventTiming.Date && ev.Heroine == s.Heroine))
                result.Errors.Add($"{GameDataWorkbook}「{EventSheet}」シート: {s.Heroine} とのデートのイベント(タイミング Date, 相手 {s.Heroine})が1行もありません");
        }

        errors.Clear();
        var topics = EventTable.ParseTopics(topicSheet.Rows, errors, knownIds, flags);
        foreach (var e in errors) result.Errors.Add($"{GameDataWorkbook}「{TopicSheet}」シート {e}");

        return (flags, events, dates, topics);
    }

    // ------------------------------------------------------------------
    // 共通
    // ------------------------------------------------------------------

    static List<XlsxReader.Sheet> ReadWorkbook(string path, ExportResult result)
    {
        try
        {
            return XlsxReader.ReadAllSheets(path);
        }
        catch (Exception e)
        {
            result.Errors.Add($"{Path.GetFileName(path)} を読めませんでした: {e.Message}");
            return null;
        }
    }

    /// <summary>中身が同じなら書かない(Unityの再インポートとGitの差分を減らす).</summary>
    static void WriteIfChanged(string path, string text)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path));
        if (File.Exists(path) && File.ReadAllText(path, Utf8NoBom) == text) return;
        File.WriteAllText(path, text, Utf8NoBom);
    }
}
