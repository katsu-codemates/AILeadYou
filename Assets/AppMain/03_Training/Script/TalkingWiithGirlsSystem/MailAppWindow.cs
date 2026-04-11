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
    // 女子パラメータ
    // [SerializeField] GirlsParameter girlsParameter = null;

    // -----------------------------------------------------------------
    // ウインドウを開く.
    // -----------------------------------------------------------------
    public async UniTask Open()
    {
        mailAppWindowTransition.gameObject.SetActive(true);
        await mailAppWindowTransition.TransitionInWait();

        // TalkNode[] talkParam = girlsParameter.
        // int res = talkButtonDialog.CreateTalkButtons(true, )

    }

    // -----------------------------------------------------------------
    // ウインドウを閉じる.
    // -----------------------------------------------------------------
    public async UniTask Close()
    {
        await mailAppWindowTransition.TransitionOutWait();
        mailAppWindowTransition.gameObject.SetActive(false);
    }
}
