using AILeadYou.Csv;
using NUnit.Framework;

namespace AILeadYou.Tests
{
    public class CsvParserTests
    {
        [Test]
        public void 普通のセルを区切って読む()
        {
            var rows = CsvParser.Parse("a,b,c\n1,2,3\n");
            Assert.AreEqual(2, rows.Count);
            CollectionAssert.AreEqual(new[] { "a", "b", "c" }, rows[0]);
            CollectionAssert.AreEqual(new[] { "1", "2", "3" }, rows[1]);
        }

        [Test]
        public void 囲んだセルの中のカンマと改行と二重引用符()
        {
            var rows = CsvParser.Parse("\"こんにちは、\n世界\",\"彼は\"\"はい\"\"と言った\",x\n");
            Assert.AreEqual(1, rows.Count);
            Assert.AreEqual("こんにちは、\n世界", rows[0][0]);
            Assert.AreEqual("彼は\"はい\"と言った", rows[0][1]);
            Assert.AreEqual("x", rows[0][2]);
        }

        [Test]
        public void 改行の種類はどれでもよい()
        {
            var rows = CsvParser.Parse("a\r\nb\rc\nd");
            Assert.AreEqual(4, rows.Count);
            Assert.AreEqual("d", rows[3][0]);
        }

        [Test]
        public void 空のセルと末尾の空セルを残す()
        {
            var rows = CsvParser.Parse("a,,c,\n");
            CollectionAssert.AreEqual(new[] { "a", "", "c", "" }, rows[0]);
        }

        [Test]
        public void BOMを外し末尾の空行を除く()
        {
            var rows = CsvParser.Parse("﻿a,b\n\n\n");
            Assert.AreEqual(1, rows.Count);
            Assert.AreEqual("a", rows[0][0]);
        }

        [Test]
        public void 途中の空行は残す()
        {
            var rows = CsvParser.Parse("a\n\nb\n");
            Assert.AreEqual(3, rows.Count);
            Assert.IsTrue(CsvParser.IsEmptyRow(rows[1]));
        }

        [Test]
        public void 空文字列は0行()
        {
            Assert.AreEqual(0, CsvParser.Parse("").Count);
            Assert.AreEqual(0, CsvParser.Parse(null).Count);
        }

        [Test]
        public void 全角スペースを削らない()
        {
            var rows = CsvParser.Parse("「女の子　恋愛」, x \n");
            Assert.AreEqual("「女の子　恋愛」", rows[0][0]);
            Assert.AreEqual(" x ", rows[0][1]);
        }
    }
}
