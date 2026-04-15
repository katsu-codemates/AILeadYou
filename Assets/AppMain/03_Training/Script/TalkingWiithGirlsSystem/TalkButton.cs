using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using Cysharp.Threading.Tasks;
using TMPro;
using Microsoft.Unity.VisualStudio.Editor;
using Unity.VisualScripting;
public class TalkButton : MonoBehaviour
{
    // トランジション
    [SerializeField] UITransition transition = null;
    // 名前テキスト
    [SerializeField] TextMeshProUGUI nameText = null;
    // 本文テキスト
    [SerializeField] TextMeshProUGUI chatText = null;
    // アイコン画像
    [SerializeField] UnityEngine.UI.Image iconImage = null;
    // クリックイベント定義.
    public class ClickEvent : UnityEvent<int>{};
    // クリックイベント.
    public ClickEvent OnClicked = new ClickEvent();
    // ボタン番号
    public int talkButtonIndex = -1;

    // ------------------------------------------------------------
    // 作成時コール.
    // ------------------------------------------------------------
    public async UniTask OnCreated( TalkNode talkNode, int index, UnityAction<int> onClick )
    {
        transition.Canvas.alpha = 0;
        nameText.text = talkNode.GetTalkName();
        chatText.text = talkNode.GetTalkParam();
        talkButtonIndex = index;
        // iconImage = "";
        OnClicked.AddListener( onClick );

        await transition.TransitionInWait();
    }

    // ------------------------------------------------------------
    // 閉じる.
    // ------------------------------------------------------------
    public async UniTask Close()
    {
        await transition.TransitionOutWait();
        Destroy( gameObject );
    }

    // ------------------------------------------------------------
    // ボタンクリックコールバック.
    // ------------------------------------------------------------
    public void OnButtonClicked()
    {
        OnClicked.Invoke( talkButtonIndex );
    }
}
