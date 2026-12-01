using System.IO;
using System.IO.Compression;
using System.Text;
using AILeadYou.Csv;
using NUnit.Framework;

namespace AILeadYou.Tests
{
    /// <summary>
    /// Excelが保存するのと同じ形の最小限の.xlsxをメモリ上で作って読む.
    /// </summary>
    public class XlsxReaderTests
    {
        const string Main = "http://schemas.openxmlformats.org/spreadsheetml/2006/main";
        const string Rel = "http://schemas.openxmlformats.org/officeDocument/2006/relationships";
        const string PkgRel = "http://schemas.openxmlformats.org/package/2006/relationships";

        static MemoryStream BuildWorkbook()
        {
            var stream = new MemoryStream();
            using (var zip = new ZipArchive(stream, ZipArchiveMode.Create, true))
            {
                Add(zip, "xl/workbook.xml",
                    $"<workbook xmlns=\"{Main}\" xmlns:r=\"{Rel}\"><sheets>" +
                    "<sheet name=\"Test_01\" sheetId=\"1\" r:id=\"rId1\"/>" +
                    "<sheet name=\"#メモ\" sheetId=\"2\" r:id=\"rId2\"/>" +
                    "</sheets></workbook>");
                Add(zip, "xl/_rels/workbook.xml.rels",
                    $"<Relationships xmlns=\"{PkgRel}\">" +
                    "<Relationship Id=\"rId1\" Type=\"worksheet\" Target=\"worksheets/sheet1.xml\"/>" +
                    "<Relationship Id=\"rId2\" Type=\"worksheet\" Target=\"/xl/worksheets/sheet2.xml\"/>" +
                    "</Relationships>");
                // 0: ふりがな付き, 1: 書式の違う部分(リッチテキスト), 2: 改行入り.
                Add(zip, "xl/sharedStrings.xml",
                    $"<sst xmlns=\"{Main}\">" +
                    "<si><t>自室</t><rPh sb=\"0\" eb=\"2\"><t>ジシツ</t></rPh></si>" +
                    "<si><r><t>「女の子</t></r><r><rPr><b/></rPr><t xml:space=\"preserve\">　恋愛」</t></r></si>" +
                    "<si><t>一行目\n二行目</t></si>" +
                    "</sst>");
                // 2行目は空、4行目のC列は飛ばしてD列に値がある.
                Add(zip, "xl/worksheets/sheet1.xml",
                    $"<worksheet xmlns=\"{Main}\"><sheetData>" +
                    "<row r=\"1\"><c r=\"A1\" t=\"s\"><v>0</v></c><c r=\"B1\"><v>2</v></c><c r=\"C1\" t=\"s\"><v>1</v></c></row>" +
                    "<row r=\"3\"><c r=\"A3\" t=\"s\"><v>2</v></c><c r=\"B3\"><v>0.1</v></c></row>" +
                    "<row r=\"4\"><c r=\"A4\" t=\"inlineStr\"><is><t>直接</t></is></c><c r=\"B4\" t=\"b\"><v>1</v></c><c r=\"D4\" t=\"str\"><v>式の結果</v></c></row>" +
                    "</sheetData></worksheet>");
                Add(zip, "xl/worksheets/sheet2.xml",
                    $"<worksheet xmlns=\"{Main}\"><sheetData/></worksheet>");
            }
            stream.Position = 0;
            return stream;
        }

        static void Add(ZipArchive zip, string name, string xml)
        {
            var entry = zip.CreateEntry(name);
            using (var writer = new StreamWriter(entry.Open(), new UTF8Encoding(false)))
            {
                writer.Write(xml);
            }
        }

        [Test]
        public void シートの名前と順番()
        {
            var sheets = XlsxReader.ReadAllSheets(BuildWorkbook());
            Assert.AreEqual(2, sheets.Count);
            Assert.AreEqual("Test_01", sheets[0].Name);
            Assert.AreEqual("#メモ", sheets[1].Name);
            Assert.AreEqual(0, sheets[1].Rows.Count);
        }

        [Test]
        public void セルの値を読む()
        {
            var rows = XlsxReader.ReadAllSheets(BuildWorkbook())[0].Rows;

            // 行番号はExcelと同じ(空の2行目も残る). 列数は一番右の列(D)に揃う.
            Assert.AreEqual(4, rows.Count);
            foreach (var row in rows) Assert.AreEqual(4, row.Length);

            CollectionAssert.AreEqual(new[] { "自室", "2", "「女の子　恋愛」", "" }, rows[0]);
            CollectionAssert.AreEqual(new[] { "", "", "", "" }, rows[1]);
            CollectionAssert.AreEqual(new[] { "一行目\n二行目", "0.1", "", "" }, rows[2]);
            CollectionAssert.AreEqual(new[] { "直接", "TRUE", "", "式の結果" }, rows[3]);
        }

        [TestCase("A1", 0)]
        [TestCase("I12", 8)]
        [TestCase("Z3", 25)]
        [TestCase("AA1", 26)]
        [TestCase("AB12", 27)]
        public void 列番号(string reference, int expected)
        {
            Assert.AreEqual(expected, XlsxReader.ColumnIndexFromReference(reference));
        }
    }
}
