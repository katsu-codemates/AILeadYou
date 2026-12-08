using System.Collections.Generic;
using UnityEngine;
using AILeadYou.Csv;

/// <summary>
/// ビルドに同梱したシナリオCSV(Resources/Scenarios/&lt;シナリオID&gt;.csv)を読み込む.
/// CSVはExcelブックから「AILeadYou > ExcelをCSVに書き出す」で作る.
/// ネットワークは使わないので、オフラインでも読める.
/// </summary>
public static class ScenarioLoader
{
    /// <summary>Resources以下のフォルダ名.</summary>
    public const string ResourcesFolder = "Scenarios";

    // 列の並び(1行目は見出し).
    const int ColPlace = 0;
    const int ColName = 1;
    const int ColTalk = 2;
    const int ColLeft = 3;
    const int ColCenter = 4;
    const int ColRight = 5;
    const int ColEffect = 6;
    const int ColSoundEffect = 7;
    const int ColBGM = 8;
    const int ColumnCount = 9;

    /// <summary>
    /// シナリオを読み込む. 見つからない・読めない場合は null.
    /// </summary>
    /// <param name="scenarioId">シナリオID(= シート名 = CSVのファイル名)</param>
    /// <param name="userName">&lt;User&gt; を置き換えるプレイヤー名</param>
    public static List<StoryData> Load(string scenarioId, string userName)
    {
        var textAsset = Resources.Load<TextAsset>($"{ResourcesFolder}/{scenarioId}");
        if (textAsset == null)
        {
            Debug.LogError($"シナリオのCSVが見つかりません: Resources/{ResourcesFolder}/{scenarioId}.csv " +
                           "(Excelのシート名を確認し、「AILeadYou > ExcelをCSVに書き出す」を実行してください)");
            return null;
        }

        var rows = CsvParser.Parse(textAsset.text);
        var list = new List<StoryData>();

        // 1行目は見出しなので飛ばす. 行番号はExcelと同じ1始まりで表示する.
        for (int i = 1; i < rows.Count; i++)
        {
            var row = rows[i];
            if (CsvParser.IsEmptyRow(row)) continue;

            if (row.Length < ColumnCount)
            {
                // 末尾の空セルが省略されていても読めるように、足りない列は空として扱う.
                var padded = new string[ColumnCount];
                for (int c = 0; c < ColumnCount; c++) padded[c] = c < row.Length ? row[c] : "";
                row = padded;
            }

            list.Add(new StoryData
            {
                Place = Clean(row[ColPlace], userName),
                Name = Clean(row[ColName], userName),
                Talk = Clean(row[ColTalk], userName),
                Left = Clean(row[ColLeft], userName),
                Center = Clean(row[ColCenter], userName),
                Right = Clean(row[ColRight], userName),
                Effect = Clean(row[ColEffect], userName),
                soundEffect = Clean(row[ColSoundEffect], userName),
                BGM = Clean(row[ColBGM], userName),
            });
        }

        if (list.Count == 0)
        {
            Debug.LogError($"シナリオ {scenarioId} に会話の行がありません(1行目は見出しとして読み飛ばします)。");
            return null;
        }
        return list;
    }

    static string Clean(string value, string userName)
    {
        if (string.IsNullOrEmpty(value)) return "";
        // 旧形式(スプレッドシート時代)の書き方も読めるようにしておく.
        value = value.Replace("<br>", "\n").Replace("<c>", ",");
        if (!string.IsNullOrEmpty(userName)) value = value.Replace("<User>", userName);
        return value;
    }
}
