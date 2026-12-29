using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Cysharp.Threading.Tasks;

public class SelectButtonDialog : MonoBehaviour
{
    // 背景のトランジション.
    [SerializeField] UITransition bgTransition = null;
    // ボタンの親.
    [SerializeField] Transform buttonParent = null;
    // ボタンのプレハブ.
    [SerializeField] SelectButton buttonPrefab = null;
    // レスポンス.
    int response = -1;
    // ボタンリスト.
    List<SelectButton> buttons = new List<SelectButton>();
    
    void Start()
    {
    }

    // ------------------------------------------------------------
    // ボタンの生成.
    // ------------------------------------------------------------
    public async UniTask<int> CreateButtons( bool bgOpen, string[] selectParams )
    {
        if( selectParams == null || selectParams.Length == 0 ) return -1;

        try
        {
            var tasks = new List<UniTask>();
            int index = 0;

            // 背景の設定.
            if (bgOpen == true)
            {
                bgTransition.gameObject.SetActive(true);
                tasks.Add(bgTransition.TransitionInWait());
            }
            else
            {
                bgTransition.gameObject.SetActive(false);
            }

            // ボタンの生成.
            foreach (var param in selectParams)
            {
                var button = Instantiate(buttonPrefab, buttonParent);
                buttons.Add(button);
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
        catch( System.OperationCanceledException e )
        {
            Debug.Log( "CreateButtons キャンセル。" );
            throw;
        }
    }

    // ------------------------------------------------------------
    // くじの演出(話題提供). ボタンを出し、光らせるボタンを順に回して、だんだん遅くして chosen で止める.
    // 止まるまではボタンを押しても何も起きない. 止まったあと、どれかのボタンを押すと閉じる.
    // ------------------------------------------------------------
    [Header("くじの演出")]
    [SerializeField] float rouletteFirstInterval = 0.05f;
    [SerializeField] float rouletteSlowdown = 1.12f;
    [SerializeField] int rouletteLaps = 3;
    [SerializeField] bool isTopicChoicePickable;

    public async UniTask ShowRoulette( bool bgOpen, string[] labels, int chosen )
    {
        if( labels == null || labels.Length == 0 ) return;
        chosen = Mathf.Clamp( chosen, 0, labels.Length - 1 );
        var token = this.GetCancellationTokenOnDestroy();

        try
        {
            var tasks = new List<UniTask>();
            if (bgOpen == true)
            {
                bgTransition.gameObject.SetActive(true);
                tasks.Add(bgTransition.TransitionInWait());
            }
            else
            {
                bgTransition.gameObject.SetActive(false);
            }

            int index = 0;
            foreach (var label in labels)
            {
                var button = Instantiate(buttonPrefab, buttonParent);
                buttons.Add(button);
                tasks.Add(button.OnCreated(label, index, OnAnyButtonClicked));
                index++;
            }
            Canvas.ForceUpdateCanvases();
            await UniTask.WhenAll(tasks);

            // 光を回す.
            int steps = labels.Length * rouletteLaps + chosen;
            float interval = rouletteFirstInterval;
            for (int i = 0; i <= steps; i++)
            {
                int lit = i % labels.Length;
                for (int b = 0; b < buttons.Count; b++) buttons[b].SetHighlight(b == lit);
                await UniTask.Delay(System.TimeSpan.FromSeconds(interval), cancellationToken: token);
                interval *= rouletteSlowdown;
            }
            for (int b = 0; b < buttons.Count; b++) buttons[b].SetHighlight(b == chosen);

            if (isTopicChoicePickable)
            {
                // 止まったあとのクリックを待つ(回っている間に押した分は数えない).
                response = -1;
                await UniTask.WaitUntil(() => response != -1, PlayerLoopTiming.Update, token);
            }
            else
            {
                // 選ばれた選択肢で自動的に進行
                response = chosen;
                await UniTask.DelayFrame(100);
            }
            await Close();

        }
        catch( System.OperationCanceledException )
        {
            Debug.Log( "ShowRoulette キャンセル。" );
            throw;
        }
    }

    // ------------------------------------------------------------
    // 会話選択の演出. ボタンを出し、少し間を置いて chosen を光らせ、自動で閉じる(ボタンを押しても何も起きない).
    // ------------------------------------------------------------
    [Header("会話選択の演出")]
    [Tooltip("ボタンを出してから光らせるまでの秒数")]
    [SerializeField] float decidedWaitBefore = 1.0f;
    [Tooltip("光らせてから閉じるまでの秒数")]
    [SerializeField] float decidedWaitAfter = 1.5f;

    public async UniTask ShowDecided( bool bgOpen, string[] labels, int chosen )
    {
        if( labels == null || labels.Length == 0 ) return;
        var token = this.GetCancellationTokenOnDestroy();

        try
        {
            var tasks = new List<UniTask>();
            bgTransition.gameObject.SetActive( bgOpen );
            if( bgOpen == true ) tasks.Add( bgTransition.TransitionInWait() );

            for( int i = 0; i < labels.Length; i++ )
            {
                var button = Instantiate( buttonPrefab, buttonParent );
                buttons.Add( button );
                tasks.Add( button.OnCreated( labels[i], i, OnAnyButtonClicked ) );
            }
            Canvas.ForceUpdateCanvases();
            await UniTask.WhenAll( tasks );

            await UniTask.Delay( System.TimeSpan.FromSeconds( decidedWaitBefore ), cancellationToken: token );
            for( int i = 0; i < buttons.Count; i++ ) buttons[i].SetHighlight( i == chosen );
            await UniTask.Delay( System.TimeSpan.FromSeconds( decidedWaitAfter ), cancellationToken: token );
            await Close();
        }
        catch( System.OperationCanceledException )
        {
            Debug.Log( "ShowDecided キャンセル。" );
            throw;
        }
    }

    // ------------------------------------------------------------
    // ダイアログを閉じる.
    // ------------------------------------------------------------
    public async UniTask Close()
    {
        // ボタンを閉じる.
        var tasks = new List<UniTask>();
        foreach( var b in buttons )
        {
            tasks.Add( b.Close() );
        }
        // 背景を閉じる.
        if( bgTransition.gameObject.activeSelf == true )
        {
            tasks.Add( bgTransition.TransitionOutWait() );
        }

        await UniTask.WhenAll( tasks );
        // 閉じたボタンは破棄されるので、リストからも外す(残すと次回のCloseで破棄済みのボタンに触れて例外になる).
        buttons.Clear();
        bgTransition.gameObject.SetActive( false );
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