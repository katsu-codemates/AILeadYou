using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Cysharp.Threading.Tasks;
using Unity.VisualScripting;
using UnityEngine.UI;

public class MenuWindow : MonoBehaviour
{
    // メニュー画面のトランジション
    [SerializeField] UITransition menuWindowTransition = null;
    // メニューボタン
    [SerializeField] Button menuButton = null;

    // オプションウィンドウ
    [SerializeField] OptionWindow optionWindow = null;
    // -----------------------------------------------------------------
    // ウインドウを開く.
    // -----------------------------------------------------------------
    public async UniTask Open()
    {
        menuWindowTransition.gameObject.SetActive(true);
        menuButton.interactable = false;
        await menuWindowTransition.TransitionInWait();
    }

    // -----------------------------------------------------------------
    // ウインドウを閉じる.
    // -----------------------------------------------------------------
    public async UniTask Close()
    {
        await menuWindowTransition.TransitionOutWait();
        menuButton.interactable = true;
        menuWindowTransition.gameObject.SetActive(false);
    }
    // -------------------------------------------------------
    // メニュー閉じる.
    // -------------------------------------------------------
    public void OnCloseMenuButtonClicked()
    {
        Close().Forget();
    }
    // -----------------------------------------------------------------
    // オプションウィンドウ開く.
    // -----------------------------------------------------------------
    public void OnOptionButtonClicked()
    {
        optionWindow.Open().Forget();
    }
    // -----------------------------------------------------------------
    // オプションウィンドウ閉じる.
    // -----------------------------------------------------------------
    public void OnCloseOptionButtonClicked()
    {
        optionWindow.Close().Forget();
    }
}
