using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using DG.Tweening;
using System.Threading;
using UnityEngine.Events;
using Cysharp.Threading.Tasks;

public class SoundTransition : MonoBehaviour
{

    

    // 設定値.
    [System.Serializable]
    public class TransitionParam
    {
        // 実行フラグ.
        public bool IsActive = true;
        // インの値.
        public Vector2 In = new Vector2(0, 1f);
        // アウトの値.
        public Vector2 Out = new Vector2(1f, 0);
    }

    // フェード設定値.
    [SerializeField] TransitionParam fade = new TransitionParam();
    // 遷移時間.
    [SerializeField] float duration = 1f;

    //! インのシークエンス.
    Sequence inSequence = null;
    //! アウトのシークエンス.
    Sequence outSequence = null;

    //! インのキャンセルトークン.
    CancellationTokenSource inCancellation = null;
    //! アウトのキャンセルトークン.
    CancellationTokenSource outCancellation = null;

    // AudioSource取得用.
    public AudioSource Audio
    {
        get
        {
            if (audio == null) audio = GetComponent<AudioSource>();
            return audio;
        }
    }

    // AudioSource保管用.
    new AudioSource audio = null;


    // ----------------------------------------------------
    // トランジションイン.
    // ----------------------------------------------------
    public void TransitionIn(UnityAction onCompleted = null)
    {
        Debug.Log("読み込みました");
        if (inSequence != null)
        {
            inSequence.Kill();
            inSequence = null;
        }
        inSequence = DOTween.Sequence();

        if (fade.IsActive == true && Audio != null)
        {
            Audio.volume = fade.In.x;

            inSequence.Join
            (
                Audio.DOFade(fade.In.y, duration)
                .SetLink(gameObject)
            );
        }

        inSequence
        .SetLink(gameObject)
        .OnComplete(() => onCompleted?.Invoke());
    }

    // ----------------------------------------------------
    // トランジションアウト.
    // ----------------------------------------------------
    public void TransitionOut(UnityAction onCompleted = null)
    {
        if (outSequence != null)
        {
            outSequence.Kill();
            outSequence = null;
        }
        outSequence = DOTween.Sequence();

        if (fade.IsActive == true && Audio != null)
        {
            Audio.volume = fade.Out.x;

            outSequence.Join
            (
                Audio.DOFade(fade.Out.y, duration)
                .SetLink(gameObject)
            );
        }

        outSequence
        .SetLink(gameObject)
        .OnComplete(() => onCompleted?.Invoke());
    }

    // ----------------------------------------------------
    // トランジションイン終了待機.
    // ----------------------------------------------------
    public async UniTask TransitionInWait()
    {
        bool isDone = false;
        if (inCancellation != null)
        {
            inCancellation.Cancel();
        }
        inCancellation = new CancellationTokenSource();

        TransitionIn(() => { isDone = true; });

        try
        {
            await UniTask.WaitUntil(() => isDone == true, PlayerLoopTiming.Update, inCancellation.Token);
        }
        catch (System.OperationCanceledException e)
        {
            Debug.Log("キャンセルされました。" + e);
            throw e;
        }

    }

    // ----------------------------------------------------
    // トランジションアウト終了待機.
    // ----------------------------------------------------
    public async UniTask TransitionOutWait()
    {
        bool isDone = false;
        if (outCancellation != null)
        {
            outCancellation.Cancel();
        }
        outCancellation = new CancellationTokenSource();

        TransitionOut(() => { isDone = true; });

        try
        {
            await UniTask.WaitUntil(() => isDone == true, PlayerLoopTiming.Update, outCancellation.Token);
        }
        catch (System.OperationCanceledException e)
        {
            Debug.Log("キャンセルされました。" + e);
            throw e;
        }

    }

    // ----------------------------------------------------
    // 破棄された時のコールバック.
    // ----------------------------------------------------
    void OnDestroy()
    {
        if (inCancellation != null)
        {
            inCancellation.Cancel();
        }
        if (outCancellation != null)
        {
            outCancellation.Cancel();
        }
    }
}
