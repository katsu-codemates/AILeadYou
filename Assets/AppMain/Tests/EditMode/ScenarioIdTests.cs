using AILeadYou.Csv;
using NUnit.Framework;

namespace AILeadYou.Tests
{
    public class ScenarioIdTests
    {
        [TestCase("Test_01")]
        [TestCase("Main_01")]
        [TestCase("Najimi_02")]
        [TestCase("WalkHome_Najimi_01")]
        [TestCase("Date2_Rikka_99")]
        public void 決まりに合うID(string id)
        {
            Assert.IsTrue(ScenarioId.IsValid(id));
            Assert.IsNull(ScenarioId.GetError(id));
        }

        [TestCase("Test_001")]   // 番号は2桁.
        [TestCase("Test_1")]
        [TestCase("Test01")]     // _ がない.
        [TestCase("01_Test")]    // 数字で始まる.
        [TestCase("Test__01")]
        [TestCase("_Test_01")]
        [TestCase("Test_01_")]
        [TestCase("Test-01")]
        [TestCase("テスト_01")]
        [TestCase("Test_01 ")]
        [TestCase("")]
        [TestCase(null)]
        public void 決まりに合わないID(string id)
        {
            Assert.IsFalse(ScenarioId.IsValid(id));
            Assert.IsNotNull(ScenarioId.GetError(id));
        }

        [Test]
        public void シャープで始まるシートは書き出さない()
        {
            Assert.IsTrue(ScenarioId.IsIgnoredSheet("#メモ"));
            Assert.IsFalse(ScenarioId.IsIgnoredSheet("Test_01"));
            Assert.IsFalse(ScenarioId.IsIgnoredSheet(null));
        }
    }
}
