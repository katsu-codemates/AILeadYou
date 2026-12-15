using System.Collections.Generic;
using AILeadYou.GameData;
using NUnit.Framework;

namespace AILeadYou.Tests
{
    public class FlagNameTests
    {
        [TestCase("MetRikka")]
        [TestCase("Najimi_ContactExchanged")]
        [TestCase("Club_Joined2")]
        [TestCase("Main_01_Cleared")]
        [TestCase("A")]
        public void 決まりに合うフラグ名(string name)
        {
            Assert.IsTrue(FlagName.IsValid(name));
            Assert.IsNull(FlagName.GetError(name));
        }

        [TestCase("なじみ_連絡先交換")]
        [TestCase("1st_Date")]
        [TestCase("_Flag")]
        [TestCase("Flag_")]
        [TestCase("Flag__A")]
        [TestCase("Flag-A")]
        [TestCase("Flag A")]
        [TestCase("Main_01")]
        [TestCase("")]
        [TestCase(null)]
        public void 決まりに合わないフラグ名(string name)
        {
            Assert.IsFalse(FlagName.IsValid(name));
            Assert.IsNotNull(FlagName.GetError(name));
        }
    }

    public class FlagListTests
    {
        [Test]
        public void 見出しを飛ばして読む()
        {
            var rows = new List<string[]>
            {
                new[] { "フラグ名", "説明" },
                new[] { "Najimi_ContactExchanged", "なじみと連絡先を交換した" },
                new[] { "", "" },
                new[] { " MetRikka ", "" },
            };
            var errors = new List<string>();
            var list = FlagList.Parse(rows, errors);

            Assert.IsEmpty(errors);
            CollectionAssert.AreEqual(new[] { "Najimi_ContactExchanged", "MetRikka" }, list.Names);
            Assert.IsTrue(list.Contains("MetRikka"));
            Assert.IsFalse(list.Contains("metrikka"));
            Assert.AreEqual("なじみと連絡先を交換した", list.GetDescription("Najimi_ContactExchanged"));
        }

        [Test]
        public void 名前の間違いと重複は行番号つきのエラー()
        {
            var rows = new List<string[]>
            {
                new[] { "フラグ名", "説明" },
                new[] { "MetRikka", "" },
                new[] { "metrikka", "大文字小文字違い" },
                new[] { "", "名前がない" },
                new[] { "なじみ", "" },
            };
            var errors = new List<string>();
            var list = FlagList.Parse(rows, errors);

            Assert.AreEqual(3, errors.Count);
            StringAssert.StartsWith("3行目", errors[0]);
            StringAssert.StartsWith("4行目", errors[1]);
            StringAssert.StartsWith("5行目", errors[2]);
            CollectionAssert.AreEqual(new[] { "MetRikka" }, list.Names);
        }

        [Test]
        public void 書き出す行は見出しつきで2列()
        {
            var list = FlagList.Parse(new List<string[]>
            {
                new[] { "フラグ名", "説明", "メモ" },
                new[] { "A_Flag", "説明A", "余分な列" },
            }, null);
            var rows = list.ToRows();
            Assert.AreEqual(2, rows.Count);
            CollectionAssert.AreEqual(new[] { "フラグ名", "説明" }, rows[0]);
            CollectionAssert.AreEqual(new[] { "A_Flag", "説明A" }, rows[1]);
        }
    }

    public class ParameterIdTests
    {
        [Test]
        public void コードと同じ名前だけを受け付ける()
        {
            Assert.IsTrue(ParameterIds.TryParse("Appearance", out var id));
            Assert.AreEqual(ParameterId.Appearance, id);
            Assert.IsFalse(ParameterIds.TryParse("appearance", out _));
            Assert.IsFalse(ParameterIds.TryParse("魅力", out _));
            Assert.IsFalse(ParameterIds.TryParse("4", out _));
            Assert.IsTrue(ParameterIds.TryParse("NajimiLovePoint", out var love));
            Assert.AreEqual(ParameterId.NajimiLovePoint, love);
            Assert.IsFalse(ParameterIds.TryParse(null, out _));
        }

        [Test]
        public void 話題パラメータと上限()
        {
            Assert.IsTrue(ParameterIds.IsTopic(ParameterId.Politics));
            Assert.IsFalse(ParameterIds.IsTopic(ParameterId.Stress));
            Assert.AreEqual(100f, ParameterIds.Max(ParameterId.Technology));
            Assert.AreEqual(200f, ParameterIds.Max(ParameterId.Addiction));
            Assert.AreEqual(200f, ParameterIds.Max(ParameterId.SumiruLovePoint));
            Assert.IsTrue(ParameterIds.IsLovePoint(ParameterId.NajimiLovePoint));
            Assert.IsFalse(ParameterIds.IsTopic(ParameterId.NajimiLovePoint));
            Assert.AreEqual(14, ParameterIds.All.Count);
        }
    }
}
