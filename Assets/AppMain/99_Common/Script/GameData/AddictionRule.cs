using System;

namespace AILeadYou.GameData
{
    /// <summary>
    /// スマホ依存度で休日を無駄にするかの計算. Unityに依存しない(数字は呼ぶ側の DateSettings から渡す).
    ///
    /// 確率(%) = (スマホ依存度 - しきい値) × 1あたりの確率 (0〜100に収める). しきい値以下なら起きない.
    /// 乱数は日付で決まるので、同じ日にやり直しても結果は変わらない.
    /// </summary>
    public static class AddictionRule
    {
        /// <summary>その日に無駄にする確率(%. 0〜100).</summary>
        public static float WasteChance(float addiction, float threshold, float ratePerPoint)
        {
            if (addiction <= threshold) return 0f;
            return Math.Max(0f, Math.Min(100f, (addiction - threshold) * ratePerPoint));
        }

        /// <summary>その日を無駄にするか.</summary>
        /// <param name="random">null なら日付から決まる乱数を使う</param>
        public static bool ShouldWaste(float addiction, float threshold, float ratePerPoint, DateTime date, Random random = null)
        {
            float chance = WasteChance(addiction, threshold, ratePerPoint);
            if (chance <= 0f) return false;
            if (chance >= 100f) return true;
            random = random ?? RandomFor(date);
            return random.NextDouble() * 100.0 < chance;
        }

        /// <summary>日付から決まる乱数(イベントのくじとは別の数にする).</summary>
        public static Random RandomFor(DateTime date)
        {
            int seed = date.Year * 10000 + date.Month * 100 + date.Day;
            return new Random(seed * 43 + 2000);
        }
    }
}
