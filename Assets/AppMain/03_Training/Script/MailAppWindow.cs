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
    // -----------------------------------------------------------------
    // ウインドウを開く.
    // -----------------------------------------------------------------
    public async UniTask Open()
    {
        mailAppWindowTransition.gameObject.SetActive(true);
        await mailAppWindowTransition.TransitionInWait();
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
