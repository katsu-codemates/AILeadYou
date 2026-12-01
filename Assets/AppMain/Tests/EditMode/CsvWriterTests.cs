using System.Collections.Generic;
using AILeadYou.Csv;
using NUnit.Framework;

namespace AILeadYou.Tests
{
    public class CsvWriterTests
    {
        [Test]
        public void 必要なセルだけを囲む()
        {
            var csv = CsvWriter.Write(new List<IList<string>>
            {
                new[] { "a", "b,c", "d\"e", "f\ng", "" },
            });
            Assert.AreEqual("a,\"b,c\",\"d\"\"e\",\"f\ng\",\n", csv);
        }

        [Test]
        public void 改行はLFに揃える()
        {
            var csv = CsvWriter.Write(new List<IList<string>> { new[] { "a\r\nb" } });
            Assert.AreEqual("\"a\nb\"\n", csv);
        }

        [Test]
        public void 書いて読むと元に戻る()
        {
            var original = new List<string[]>
            {
                new[] { "場所", "キャラ", "内容" },
                new[] { "自室＿夜", "2", "「女の子　恋愛」、\"検索\"\nしてみよう" },
                new[] { "", "30", "はい,いいえ" },
            };
            var csv = CsvWriter.Write(original);
            var parsed = CsvParser.Parse(csv);

            Assert.AreEqual(original.Count, parsed.Count);
            for (int i = 0; i < original.Count; i++)
            {
                CollectionAssert.AreEqual(original[i], parsed[i]);
            }
        }
    }
}
