using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using System.Xml.Linq;

namespace AILeadYou.Csv
{
    /// <summary>
    /// Excelブック(.xlsx)のシートを文字列の表として読むクラス.
    /// .xlsxはXMLファイルをzipにまとめた形式なので、外部ライブラリなしで読める.
    /// 書式(色・罫線など)や数式は読まず、セルに表示される値だけを取り出す.
    /// </summary>
    public static class XlsxReader
    {
        public class Sheet
        {
            /// <summary>シート名.</summary>
            public string Name;
            /// <summary>行ごとのセル. Rows[0] がExcelの1行目. 列数はシート内で揃えてある.</summary>
            public List<string[]> Rows = new List<string[]>();
        }

        static readonly XNamespace MainNs = "http://schemas.openxmlformats.org/spreadsheetml/2006/main";
        static readonly XNamespace RelNs = "http://schemas.openxmlformats.org/officeDocument/2006/relationships";
        static readonly XNamespace PackageRelNs = "http://schemas.openxmlformats.org/package/2006/relationships";

        /// <summary>
        /// ファイルからすべてのシートを読む.
        /// Excelで開いたままでも読めるように、共有モードで開く.
        /// </summary>
        public static List<Sheet> ReadAllSheets(string path)
        {
            using (var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
            {
                return ReadAllSheets(stream);
            }
        }

        public static List<Sheet> ReadAllSheets(Stream stream)
        {
            using (var zip = new ZipArchive(stream, ZipArchiveMode.Read, true))
            {
                var sharedStrings = ReadSharedStrings(zip);
                var relTargets = ReadWorkbookRelations(zip);

                var workbook = LoadXml(zip, "xl/workbook.xml");
                if (workbook == null) throw new InvalidDataException("xl/workbook.xml が見つかりません。.xlsx形式のファイルか確認してください。");

                var result = new List<Sheet>();
                foreach (var sheetElement in workbook.Descendants(MainNs + "sheet"))
                {
                    string name = (string)sheetElement.Attribute("name");
                    string relId = (string)sheetElement.Attribute(RelNs + "id");
                    if (name == null || relId == null || !relTargets.TryGetValue(relId, out var target)) continue;

                    var sheetXml = LoadXml(zip, target);
                    if (sheetXml == null) continue;

                    result.Add(new Sheet { Name = name, Rows = ReadRows(sheetXml, sharedStrings) });
                }
                return result;
            }
        }

        // ------------------------------------------------------------------
        // 共有文字列(セルの文字列はここにまとめて入っている).
        // ------------------------------------------------------------------
        static List<string> ReadSharedStrings(ZipArchive zip)
        {
            var list = new List<string>();
            var xml = LoadXml(zip, "xl/sharedStrings.xml");
            if (xml == null) return list;

            foreach (var si in xml.Root.Elements(MainNs + "si"))
            {
                list.Add(ReadRichText(si));
            }
            return list;
        }

        /// <summary>
        /// &lt;si&gt; や &lt;is&gt; の文字列を取り出す.
        /// 日本語のExcelが付けるふりがな(&lt;rPh&gt;)は含めない.
        /// </summary>
        static string ReadRichText(XElement element)
        {
            var sb = new StringBuilder();
            foreach (var child in element.Elements())
            {
                if (child.Name == MainNs + "t")
                {
                    sb.Append(child.Value);
                }
                else if (child.Name == MainNs + "r")
                {
                    foreach (var t in child.Elements(MainNs + "t")) sb.Append(t.Value);
                }
            }
            return sb.ToString();
        }

        // ------------------------------------------------------------------
        // シートIDからシートのXMLファイルの場所を引く表.
        // ------------------------------------------------------------------
        static Dictionary<string, string> ReadWorkbookRelations(ZipArchive zip)
        {
            var map = new Dictionary<string, string>();
            var xml = LoadXml(zip, "xl/_rels/workbook.xml.rels");
            if (xml == null) return map;

            foreach (var rel in xml.Root.Elements(PackageRelNs + "Relationship"))
            {
                string id = (string)rel.Attribute("Id");
                string target = (string)rel.Attribute("Target");
                if (id == null || target == null) continue;

                // "worksheets/sheet1.xml" (xl/からの相対) と "/xl/worksheets/sheet1.xml" (絶対) の両方がある.
                target = target.StartsWith("/") ? target.Substring(1) : "xl/" + target;
                map[id] = target;
            }
            return map;
        }

        // ------------------------------------------------------------------
        // シートの行を読む.
        // ------------------------------------------------------------------
        static List<string[]> ReadRows(XDocument sheetXml, List<string> sharedStrings)
        {
            // 行番号(0始まり) → (列番号 → 値)
            var cells = new SortedDictionary<int, Dictionary<int, string>>();
            int maxColumn = -1;
            int nextRowIndex = 0;

            foreach (var rowElement in sheetXml.Descendants(MainNs + "row"))
            {
                int rowIndex = nextRowIndex;
                var rAttr = (string)rowElement.Attribute("r");
                if (rAttr != null && int.TryParse(rAttr, out int r)) rowIndex = r - 1;
                nextRowIndex = rowIndex + 1;

                var rowCells = new Dictionary<int, string>();
                int nextColumn = 0;
                foreach (var c in rowElement.Elements(MainNs + "c"))
                {
                    int column = nextColumn;
                    var refAttr = (string)c.Attribute("r");
                    if (refAttr != null) column = ColumnIndexFromReference(refAttr);
                    nextColumn = column + 1;

                    string value = ReadCellValue(c, sharedStrings);
                    if (string.IsNullOrEmpty(value)) continue;

                    rowCells[column] = value;
                    if (column > maxColumn) maxColumn = column;
                }

                if (rowCells.Count > 0) cells[rowIndex] = rowCells;
            }

            var rows = new List<string[]>();
            if (cells.Count == 0) return rows;

            // 途中の空行も残す(行番号をExcelと一致させ、エラー表示で何行目か分かるように).
            int lastRow = cells.Keys.Last();
            int columnCount = maxColumn + 1;
            for (int rowIndex = 0; rowIndex <= lastRow; rowIndex++)
            {
                var row = new string[columnCount];
                for (int col = 0; col < columnCount; col++) row[col] = "";
                if (cells.TryGetValue(rowIndex, out var rowCells))
                {
                    foreach (var kv in rowCells) row[kv.Key] = kv.Value;
                }
                rows.Add(row);
            }
            return rows;
        }

        static string ReadCellValue(XElement c, List<string> sharedStrings)
        {
            string type = (string)c.Attribute("t");
            var v = c.Element(MainNs + "v");

            switch (type)
            {
                case "s":
                    // 共有文字列の番号.
                    if (v != null && int.TryParse(v.Value, out int index) && index >= 0 && index < sharedStrings.Count)
                        return sharedStrings[index];
                    return "";
                case "inlineStr":
                    var isElement = c.Element(MainNs + "is");
                    return isElement != null ? ReadRichText(isElement) : "";
                case "b":
                    return v != null && v.Value == "1" ? "TRUE" : "FALSE";
                case "str":
                case "e":
                    return v != null ? v.Value : "";
                default:
                    // 数値. 0.1 が 0.10000000000000001 のように保存されるので、15桁で丸めて書く.
                    if (v == null) return "";
                    if (double.TryParse(v.Value, NumberStyles.Float, CultureInfo.InvariantCulture, out double number))
                        return number.ToString("G15", CultureInfo.InvariantCulture);
                    return v.Value;
            }
        }

        /// <summary>
        /// "AB12" → 27 (0始まりの列番号).
        /// </summary>
        public static int ColumnIndexFromReference(string cellReference)
        {
            int column = 0;
            foreach (char ch in cellReference)
            {
                if (ch >= 'A' && ch <= 'Z') column = column * 26 + (ch - 'A' + 1);
                else if (ch >= 'a' && ch <= 'z') column = column * 26 + (ch - 'a' + 1);
                else break;
            }
            return column - 1;
        }

        static XDocument LoadXml(ZipArchive zip, string entryName)
        {
            var entry = zip.GetEntry(entryName);
            if (entry == null) return null;
            using (var s = entry.Open())
            {
                return XDocument.Load(s);
            }
        }
    }
}
