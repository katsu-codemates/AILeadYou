using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Cysharp.Threading.Tasks;
using Unity.VisualScripting;
using UnityEngine.UI;

public class MailAppWindow : MonoBehaviour
{
    // メール画面のトランジション
    [SerializeField] UITransition mailAppWindowTransition = null;
    // トーク画面選択肢
    [SerializeField] TalkButtonDialog talkButtonDialog = null;

    // -----------------------------------------------------------------
    // ウインドウを開く.
    // -----------------------------------------------------------------
    public async UniTask Open()
    {
        mailAppWindowTransition.gameObject.SetActive(true);
        await mailAppWindowTransition.TransitionInWait();

        // 仮実装
        List<TalkNode> talkNodes = new List<TalkNode>(); 
        talkNodes.Add(new TalkNode("花子", "おはよう"));
        talkNodes.Add(new TalkNode("太郎", "こんにちは"));
        talkNodes.Add(new TalkNode("イモコ", "こんばんは"));
        talkNodes.Add(new TalkNode("タイシ", "日、出"));
        int res = await talkButtonDialog.CreateTalkButtons(talkNodes);

    }

    // -----------------------------------------------------------------
    // ウインドウを閉じる.
    // -----------------------------------------------------------------
    public async UniTask Close()
    {
        await mailAppWindowTransition.TransitionOutWait();
        mailAppWindowTransition.gameObject.SetActive(false);
    }

    public void OnBgClicked()
    {
        Close().Forget();
    }
}
