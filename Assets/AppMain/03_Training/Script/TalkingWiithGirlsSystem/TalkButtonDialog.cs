using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using Cysharp.Threading.Tasks;
using TMPro;
using System;

public class TalkButtonDialog : MonoBehaviour
{
    // 背景トランジション
    // [SerializeField] UITransition bgTransition = null; 
    // トーク画面トランジション
    [SerializeField] UITransition talkWindowTransition = null;
    // ボタンの親
    [SerializeField] Transform buttonParent = null;
    // ボタンのプレハブ
    [SerializeField] TalkButton talkButtonPrefab = null;
    // レスポンス
    int response = -1;
    // 選ばずにやめたか
    bool cancelled = false;
    // ボタンリスト
    [SerializeField] List<TalkButton> talkButtons = new List<TalkButton>();

    // ボタンの生成. 押されたボタンの番号を返す(Cancel でやめたら -1).
    // closeWindow = false なら、選んだあともメール画面(talkWindowTransition)は閉じず、ボタンだけ消す.
    public async UniTask<int> CreateTalkButtons(List<TalkNode> talkParams, bool closeWindow = true)
    {
        if (talkParams == null || talkParams.Count == 0) return -1;
        response = -1;
        cancelled = false;

        try
        {
            var tasks = new List<UniTask>();
            int index = 0;

            // ボタンの生成
            foreach (var param in talkParams)
            {
                var button = Instantiate(talkButtonPrefab, buttonParent);
                talkButtons.Add(button);
                tasks.Add(button.OnCreated(param, index, OnAnyButtonClicked));
                index++;
            }

            // レイアウトグループの確実な反映のためにキャンバスを更新.
            Canvas.ForceUpdateCanvases();

            await UniTask.WhenAll(tasks);

            // ここで何かしらのボタンが押されるまで待機.
            await UniTask.WaitUntil(() => response != -1 || cancelled, PlayerLoopTiming.Update, this.GetCancellationTokenOnDestroy());
            var res = cancelled ? -1 : response;
            // 閉じる.
            await Close(closeWindow);

            return res;
        }
        catch (System.OperationCanceledException e )
        {
            Debug.Log("CreateTalkButtons キャンセル");
            throw;
        }
    }

    // ------------------------------------------------------------
    // ダイアログを閉じる.
    // ------------------------------------------------------------
    public async UniTask Close(bool closeWindow = true)
    {
        // ボタンを閉じる.
        var tasks = new List<UniTask>();
        foreach( var b in talkButtons )
        {
            tasks.Add( b.Close() );
        }
        // 背景を閉じる.
        if( closeWindow && talkWindowTransition.gameObject.activeSelf == true )
        {
            tasks.Add( talkWindowTransition.TransitionOutWait() );
        }

        await UniTask.WhenAll( tasks );
        // 閉じたボタンは破棄されるので、リストからも外す(残すと次回のCloseで破棄済みのボタンに触れて例外になる).
        talkButtons.Clear();
        if( closeWindow ) talkWindowTransition.gameObject.SetActive( false );
        response = -1;
    }

    // ------------------------------------------------------------
    // 選ばずにやめる(CreateTalkButtons は -1 を返す).
    // ------------------------------------------------------------
    public void Cancel()
    {
        cancelled = true;
    }

    // ------------------------------------------------------------
    // どれかのボタンを押した時の処理.
    // ------------------------------------------------------------
    void OnAnyButtonClicked( int index )
    {
        // レスポンスを決定.
        Debug.Log( index + "をクリック" );
        response = index;
    }
}
