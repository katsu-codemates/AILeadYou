using System;
using System.Collections.Generic;

namespace AILeadYou.GameData
{
    /// <summary>
    /// 外出先の場所. イベント表の「場所」列には、この名前をそのまま書く.
    /// 名前を変えると、Excelの名前も変える必要がある.
    /// </summary>
    public enum PlaceId
    {
        // 育成系.
        Gym,        // ジム(魅力)
        Amusement,  // 遊園地(度胸)
        Orphanage,  // 児童養護施設(優しさ)
        Museum,     // 博物館(器用さ)
        Zoo,        // 動物園(スマホ依存度減少)
        Aquarium,   // 水族館(ストレス減少)

        // 買い物.
        GStore,     // ラマンチャマート(雑貨屋・プレゼント)
        DStore,     // ソコカラマインド(ドラッグストア・薬)
        BStore,     // カシオペヤ書房(本屋)

        // その他.
        Park,       // 公園
        Shrine,     // 神社
    }

    public static class PlaceIds
    {
        static readonly PlaceId[] all = (PlaceId[])Enum.GetValues(typeof(PlaceId));

        public static IReadOnlyList<PlaceId> All => all;

        /// <summary>Excelに書かれた名前から場所を引く. 大文字小文字も含めて完全に一致したときだけ成功する.</summary>
        public static bool TryParse(string name, out PlaceId id)
        {
            foreach (var candidate in all)
            {
                if (string.Equals(candidate.ToString(), name, StringComparison.Ordinal))
                {
                    id = candidate;
                    return true;
                }
            }
            id = default;
            return false;
        }

        /// <summary>エラー表示用: 使える名前の一覧.</summary>
        public static string NameList => string.Join(", ", all);
    }
}
