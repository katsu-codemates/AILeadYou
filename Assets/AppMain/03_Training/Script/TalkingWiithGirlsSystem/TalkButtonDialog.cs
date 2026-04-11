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
    // ボタンリスト
    [SerializeField] List<TalkButton> talkButtons = new List<TalkButton>();

    // ボタンの生成
    public async UniTask<int> CreateTalkButtons(bool windowOpen, TalkNode[] talkParams)
    {
        if (talkParams == null || talkParams.Length == 0) return -1;

        try
        {
            var tasks = new List<UniTask>();
            int index = 0;

            // 背景の設定.
            if (windowOpen == true)
            {
                talkWindowTransition.gameObject.SetActive(true);
                tasks.Add(talkWindowTransition.TransitionInWait());
            }
            else
            {
                talkWindowTransition.gameObject.SetActive(false);
            }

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
            await UniTask.WaitUntil(() => response != -1, PlayerLoopTiming.Update, this.GetCancellationTokenOnDestroy());
            var res = response;
            // 閉じる.
            await Close();

            return res;
        }
        catch (System.OperationCanceledException e )
        {
            Debug.Log("CreateTalkButtons キャンセル");
            throw e;
        }
    }

    // ------------------------------------------------------------
    // ダイアログを閉じる.
    // ------------------------------------------------------------
    public async UniTask Close()
    {
        // ボタンを閉じる.
        var tasks = new List<UniTask>();
        foreach( var b in talkButtons )
        {
            tasks.Add( b.Close() );
        }
        // 背景を閉じる.
        if( talkWindowTransition.gameObject.activeSelf == true )
        {
            tasks.Add( talkWindowTransition.TransitionOutWait() );
        }

        await UniTask.WhenAll( tasks );
        talkWindowTransition.gameObject.SetActive( false );
        response = -1;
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
