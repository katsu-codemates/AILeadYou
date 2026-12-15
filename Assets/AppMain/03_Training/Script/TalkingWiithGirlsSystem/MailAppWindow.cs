using System;
using System.Collections.Generic;
using UnityEngine;
using Cysharp.Threading.Tasks;
using AILeadYou.GameData;

/// <summary>
/// メール画面. デートに誘う相手を選び、誘い文と返事をトーク画面(ChatSystem)の吹き出しで見せる.
///
/// 流れ: 相手の一覧(解禁フラグが立ったヒロインだけ) → 選ぶ → 自分の誘い文 → 相手の返事 → 結果の1行
///       → 背景をクリックで閉じる.
/// 予約があるとき・誘える相手がいないときは、そのことを1行出すだけで誘えない(その日の行動は使わない).
/// </summary>
public class MailAppWindow : MonoBehaviour
{
    // メール画面のトランジション
    [SerializeField] UITransition mailAppWindowTransition = null;
    // トーク画面選択肢
    [SerializeField] TalkButtonDialog talkButtonDialog = null;
    // トーク画面(吹き出し). 未設定なら子から探す.
    [SerializeField] ChatSystem chatSystem = null;

    [Header("吹き出しの間隔(秒)")]
    [SerializeField] float messageInterval = 0.8f;

    enum Phase
    {
        Closed,
        // 相手を選んでいる
        Selecting,
        // 吹き出しを出している途中
        Talking,
        // 結果を出し終わり、背景のクリックを待っている
        WaitingClose,
    }
    Phase phase = Phase.Closed;
    bool closeRequested = false;

    // 相手の一覧(TalkButtons の親). 吹き出しを出すあいだは隠す.
    GameObject TalkList => talkButtonDialog != null && talkButtonDialog.transform.parent != null
        ? talkButtonDialog.transform.parent.gameObject : null;

    // このオブジェクトは最初は非表示で Awake が遅れるので、使うときに探す.
    ChatSystem Chat
    {
        get
        {
            if (chatSystem == null) chatSystem = GetComponentInChildren<ChatSystem>(true);
            return chatSystem;
        }
    }

    // -----------------------------------------------------------------
    // デートに誘う. 誘ったら結果を返す(やめたとき・誘えなかったときは null).
    // OKなら予約まで済ませる. ストレスの増減は呼んだ側で行う.
    // -----------------------------------------------------------------
    /// <param name="isHoliday">その日が土日祝か(予約日を決めるのに使う)</param>
    public async UniTask<DateInviteResult> OpenForInvite(Func<DateTime, bool> isHoliday)
    {
        var state = GameSession.Current;
        var table = GameSession.Dates;

        ShowList(true);
        mailAppWindowTransition.gameObject.SetActive(true);
        await mailAppWindowTransition.TransitionInWait();

        if (!DatePlanner.CanInvite(state))
        {
            var day = state.DateReservedDate.Value;
            await ShowNotice($"{HeroineIds.DisplayName(state.DateHeroine.Value)}と {day.Month}/{day.Day} にデートの約束があります");
            return null;
        }

        var heroines = DatePlanner.InvitableHeroines(table, state);
        if (heroines.Count == 0)
        {
            await ShowNotice("まだデートに誘える相手がいません");
            return null;
        }

        // 相手を選ぶ.
        var nodes = new List<TalkNode>();
        foreach (var h in heroines) nodes.Add(new TalkNode(HeroineIds.DisplayName(h), "デートに誘う"));
        phase = Phase.Selecting;
        int index = await talkButtonDialog.CreateTalkButtons(nodes, false);
        if (index < 0 || index >= heroines.Count)
        {
            await CloseWindow();
            return null;
        }

        var heroine = heroines[index];
        var result = DatePlanner.Invite(table, state, heroine, isHoliday);
        if (result == null)
        {
            await CloseWindow();
            return null;
        }

        // 吹き出しで見せる.
        phase = Phase.Talking;
        string name = HeroineIds.DisplayName(heroine);
        ShowList(false);
        Chat.gameObject.SetActive(true);
        Chat.Begin(name);
        Chat.AddMessage(ChatRoll.MINE, result.InviteText);
        await UniTask.Delay(TimeSpan.FromSeconds(messageInterval), cancellationToken: this.GetCancellationTokenOnDestroy());
        Chat.AddMessage(ChatRoll.OTHERS, result.ReplyText);
        await UniTask.Delay(TimeSpan.FromSeconds(messageInterval), cancellationToken: this.GetCancellationTokenOnDestroy());
        Chat.AddMessage(ChatRoll.SYSTEM, result.Accepted
            ? $"{result.ReservedDate.Value.Month}/{result.ReservedDate.Value.Day} に{name}とデートの約束をした"
            : $"{name}に断られてしまった");
        Debug.Log($"デートに誘う: {heroine} 成功率{result.SuccessRate}% → {(result.Accepted ? "OK" : "NG")}");

        await WaitBgClick();
        return result;
    }

    // -----------------------------------------------------------------
    // お知らせを1行出し、背景のクリックで閉じる.
    // -----------------------------------------------------------------
    async UniTask ShowNotice(string message)
    {
        ShowList(false);
        Chat.gameObject.SetActive(true);
        Chat.Begin("メール");
        Chat.AddMessage(ChatRoll.SYSTEM, message);
        await WaitBgClick();
    }

    async UniTask WaitBgClick()
    {
        phase = Phase.WaitingClose;
        closeRequested = false;
        await UniTask.WaitUntil(() => closeRequested, PlayerLoopTiming.Update, this.GetCancellationTokenOnDestroy());
        await CloseWindow();
    }

    // 相手の一覧とトーク画面を切り替える.
    void ShowList(bool show)
    {
        if (TalkList != null) TalkList.SetActive(show);
        if (Chat != null) Chat.gameObject.SetActive(!show);
    }

    // -----------------------------------------------------------------
    // ウインドウを閉じる.
    // -----------------------------------------------------------------
    public async UniTask Close()
    {
        await mailAppWindowTransition.TransitionOutWait();
        mailAppWindowTransition.gameObject.SetActive(false);
    }

    async UniTask CloseWindow()
    {
        phase = Phase.Closed;
        await Close();
        ShowList(true);
    }

    // -----------------------------------------------------------------
    // 背景のクリック. 選んでいる途中ならやめる、結果を出し終わっていたら閉じる.
    // -----------------------------------------------------------------
    public void OnBgClicked()
    {
        switch (phase)
        {
            case Phase.Selecting:
                talkButtonDialog.Cancel();
                break;
            case Phase.WaitingClose:
                closeRequested = true;
                break;
            case Phase.Talking:
                // 吹き出しを出し終わるまでは閉じない.
                break;
            default:
                Close().Forget();
                break;
        }
    }
}
