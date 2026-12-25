using UnityEngine;

/// <summary>
/// デートとスマホ依存度の調整用の数字(仮). アセットを1つ作り、GameCalendar と TrainingView の欄に設定する.
/// (Project ウィンドウで右クリック > Create > AILeadYou > DateSettings)
/// ヒロインごとの数字(基本成功率など)はゲームデータ.xlsx の「デート」シートにある.
/// </summary>
[CreateAssetMenu(menuName = "AILeadYou/DateSettings", fileName = "DateSettings")]
public class DateSettings : ScriptableObject
{
    [Header("休日を無駄にする(スマホ依存度)")]
    [Tooltip("スマホ依存度がこの値を超えると、休日を無駄にすることがある(スマホ依存度は0〜200)")]
    public float wasteThreshold = 100f;

    [Tooltip("しきい値を1超えるごとに、無駄にする確率が何%上がるか")]
    public float wasteRatePerPoint = 1f;

    [Tooltip("無駄にした日のあとのスマホ依存度の増減(マイナスで減る)")]
    public float addictionAfterWaste = -30f;

    [Header("デートに誘う")]
    [Tooltip("デートに誘ったとき(OKでも断られても)のスマホ依存度の増減(マイナスで減る)")]
    public float inviteAddiction = -10f;
}
