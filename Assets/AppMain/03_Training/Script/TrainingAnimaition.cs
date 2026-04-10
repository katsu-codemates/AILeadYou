using System.Collections;
using System.Collections.Generic;
using Microsoft.Unity.VisualStudio.Editor;
using UnityEngine;
using System.Threading;
using UnityEngine.Events;
using Cysharp.Threading.Tasks;
using TMPro;

public class TrainingAnimaition : MonoBehaviour
{
    // アニメーションするキャラ画像
    [SerializeField] RectTransform characterRect = null;
    [SerializeField] UnityEngine.UI.Image characterImage = null;

    // 結果表示テキスト
    [SerializeField] TextMeshProUGUI assinmentText = null;

    // キャンセルトークン
    CancellationTokenSource cancellation = null;

    // ボタンブロッカー
    [SerializeField] GameObject ButtonBlocker = null;

    public async UniTask Animate(float trainingResult, UnityAction onCompleted = null)
    {
        ButtonBlocker.SetActive(true);
        characterRect.rotation = Quaternion.Euler(0f, 0f, -25f);
        await UniTask.Delay((int)300f);
        characterRect.rotation = Quaternion.Euler(0f, 0f, 25f);
        await UniTask.Delay((int)300f);

        characterRect.rotation = Quaternion.Euler(0f, 0f, 0f);
        assinmentText.gameObject.SetActive(true);

        switch (trainingResult)
        {
            case 0: // so-so
                characterImage.color = new Color(0f, 0f, 1f, 1f);
                assinmentText.text = "so-so";
                assinmentText.color = new Color(0f, 0f, 1f, 1f);
                break;
            case 1: // good
                characterImage.color = new Color(0f, 1f, 0f, 1f);
                assinmentText.text = "good";
                assinmentText.color = new Color(0f, 1f, 0f, 1f);
                break;
            case 2: // great
                characterImage.color = new Color(1f, 0f, 0f, 1f);
                assinmentText.text = "great";
                assinmentText.color = new Color(1f, 0f, 0f, 1f);
                break;
            case 3: // perfect
                characterImage.color = new Color(1f, 1f, 0f, 1f);
                assinmentText.text = "perfect";
                assinmentText.color = new Color(1f, 1f, 0f, 1f);
                break;
            default: Debug.LogWarning("不正な確率番号"); break;
        }

        await UniTask.Delay((int)300f);
        characterImage.color = new Color(0f, 0f, 0f, 1f);
        assinmentText.gameObject.SetActive(false);
        ButtonBlocker.SetActive(false);

        onCompleted?.Invoke();
    }

    public async UniTask AnimationWait(float trainingResult)
    {
        if (cancellation != null)
        {
            cancellation.Cancel();
            cancellation.Dispose();
        }
        cancellation = new CancellationTokenSource();

        
        try
        {
            await Animate(trainingResult);
        }
        catch (System.OperationCanceledException e)
        {
            Debug.Log("アニメーションキャンセル:" + e);
        }
    }

    void OnDestroy()
    {
        if (cancellation != null)
        {
            cancellation.Cancel();
            cancellation.Dispose();
        }
    }
}
