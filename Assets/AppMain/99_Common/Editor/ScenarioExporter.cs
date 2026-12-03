using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using AILeadYou.Csv;
using UnityEditor;
using UnityEngine;

/// <summary>
/// シナリオのExcelブック(ScenarioData/*.xlsx)の各シートを
/// Assets/AppMain/Resources/Scenarios/&lt;シート名&gt;.csv に書き出すメニュー.
///
/// ・シート名がシナリオIDになる(決まりは ScenarioId を参照)
/// ・シート名が # で始まるシートは書き出さない(メモ・下書き用)
/// ・ブックから消えたシナリオのCSVは削除する(書き出し先はこのメニュー専用)
/// ・決まりに合わないシートや重複があれば、何も書き換えずにエラーを出す
/// </summary>
public static class ScenarioExporter
{
    /// <summary>ブックを置くフォルダ(プロジェクトのルートからの相対パス). Assetsの外なのでビルドには入らない.</summary>
    public const string WorkbookFolder = "ScenarioData";

    /// <summary>CSVの書き出し先.</summary>
    public const string OutputFolder = "Assets/AppMain/Resources/" + ScenarioLoader.ResourcesFolder;

    [MenuItem("AILeadYou/シナリオをCSVに書き出す")]
    public static void ExportMenu()
    {
        var result = Export();
        if (result.Errors.Count > 0)
        {
            var message = string.Join("\n", result.Errors);
            Debug.LogError("シナリオの書き出しを中止しました。\n" + message);
            EditorUtility.DisplayDialog("シナリオの書き出し", "エラーがあるため書き出しませんでした。\n\n" + message, "OK");
            return;
        }

        var summary = $"{result.Written.Count}件を書き出しました" +
                      (result.Deleted.Count > 0 ? $"、{result.Deleted.Count}件を削除しました" : "") +
                      (result.Skipped.Count > 0 ? $"(# で始まる {result.Skipped.Count}シートは対象外)" : "");
        Debug.Log("シナリオの書き出し: " + summary + "\n" +
                  string.Join("\n", result.Written.Select(id => "  " + id)) +
                  (result.Deleted.Count > 0 ? "\n削除: " + string.Join(", ", result.Deleted) : ""));
        EditorUtility.DisplayDialog("シナリオの書き出し", summary + "。", "OK");
    }

    public class ExportResult
    {
        public List<string> Written = new List<string>();
        public List<string> Deleted = new List<string>();
        public List<string> Skipped = new List<string>();
        public List<string> Errors = new List<string>();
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
        if (workbooks.Count == 0)
        {
            result.Errors.Add($"{WorkbookFolder}/ に .xlsx がありません。");
            return result;
        }

        // シナリオID → (ブック名, 行). まず全部読んで確かめてから書き出す.
        var scenarios = new Dictionary<string, (string workbook, List<string[]> rows)>(StringComparer.OrdinalIgnoreCase);
        foreach (var path in workbooks)
        {
            string workbookName = Path.GetFileName(path);
            List<XlsxReader.Sheet> sheets;
            try
            {
                sheets = XlsxReader.ReadAllSheets(path);
            }
            catch (Exception e)
            {
                result.Errors.Add($"{workbookName} を読めませんでした: {e.Message}");
                continue;
            }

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

        if (result.Errors.Count > 0) return result;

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

        var utf8NoBom = new UTF8Encoding(false);
        foreach (var kv in scenarios.OrderBy(kv => kv.Key, StringComparer.Ordinal))
        {
            string csv = CsvWriter.Write(kv.Value.rows);
            string outPath = Path.Combine(outputDir, kv.Key + ".csv");

            // 中身が同じなら書かない(Unityの再インポートとGitの差分を減らす).
            if (!File.Exists(outPath) || File.ReadAllText(outPath, utf8NoBom) != csv)
            {
                File.WriteAllText(outPath, csv, utf8NoBom);
            }
            result.Written.Add(kv.Key);
        }

        AssetDatabase.Refresh();
        return result;
    }
}
