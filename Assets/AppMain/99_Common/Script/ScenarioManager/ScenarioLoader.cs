using System.Collections.Generic;
using UnityEngine;
using AILeadYou.Csv;
using AILeadYou.GameData;

/// <summary>
/// ビルドに同梱したシナリオCSV(Resources/Scenarios/&lt;シナリオID&gt;.csv)を読み込む.
/// CSVはExcelブックから「AILeadYou > ExcelをCSVに書き出す」で作る.
/// ネットワークは使わないので、オフラインでも読める.
/// </summary>
public static class ScenarioLoader
{
    /// <summary>Resources以下のフォルダ名.</summary>
    public const string ResourcesFolder = "Scenarios";

    /// <summary>
    /// シナリオを読み込む. 見つからない・読めない場合は null.
    /// 命令(選択肢・条件分岐・効果)の書き間違いは書き出しのときに確かめてあるが、ここでも見つけたらエラーを出して null を返す.
    /// </summary>
    /// <param name="scenarioId">シナリオID(= シート名 = CSVのファイル名)</param>
    public static ScenarioScript Load(string scenarioId)
    {
        var textAsset = Resources.Load<TextAsset>($"{ResourcesFolder}/{scenarioId}");
        if (textAsset == null)
        {
            Debug.LogError($"シナリオのCSVが見つかりません: Resources/{ResourcesFolder}/{scenarioId}.csv " +
                           "(Excelのシート名を確認し、「AILeadYou > ExcelをCSVに書き出す」を実行してください)");
            return null;
        }

        var errors = new List<string>();
        var script = ScenarioScript.Parse(CsvParser.Parse(textAsset.text), errors);
        if (errors.Count > 0)
        {
            Debug.LogError($"シナリオ {scenarioId} に書き間違いがあります。\n" + string.Join("\n", errors));
            return null;
        }
        if (script.Nodes.Count == 0)
        {
            Debug.LogError($"シナリオ {scenarioId} に会話の行がありません(1行目は見出しとして読み飛ばします)。");
            return null;
        }
        return script;
    }

    /// <summary>セリフの行を画面用の StoryData にする.</summary>
    /// <param name="userName">&lt;User&gt; を置き換えるプレイヤー名</param>
    public static StoryData ToStoryData(LineNode line, string userName)
    {
        var c = line.Cells;
        return new StoryData
        {
            Place = Clean(c[ScenarioScript.ColPlace], userName),
            Name = Clean(c[ScenarioScript.ColName], userName),
            Talk = Clean(c[ScenarioScript.ColTalk], userName),
            Left = Clean(c[ScenarioScript.ColLeft], userName),
            Center = Clean(c[ScenarioScript.ColCenter], userName),
            Right = Clean(c[ScenarioScript.ColRight], userName),
            Effect = Clean(c[ScenarioScript.ColEffect], userName),
            soundEffect = Clean(c[ScenarioScript.ColSoundEffect], userName),
            BGM = Clean(c[ScenarioScript.ColBGM], userName),
        };
    }

    /// <summary>ボタンなどに出す文字を整える(&lt;User&gt; の置き換えなど).</summary>
    public static string Clean(string value, string userName)
    {
        if (string.IsNullOrEmpty(value)) return "";
        // 旧形式(スプレッドシート時代)の書き方も読めるようにしておく.
        value = value.Replace("<br>", "\n").Replace("<c>", ",");
        if (!string.IsNullOrEmpty(userName)) value = value.Replace("<User>", userName);
        return value;
    }
}
