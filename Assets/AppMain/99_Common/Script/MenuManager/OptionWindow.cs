using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Cysharp.Threading.Tasks;
using UnityEngine.UI;
using System;
using UniRx;

public class OptionWindow : MonoBehaviour
{
    // オプション画面のトランジション
    [SerializeField] UITransition OptionWindowTransition = null;

    // BGMの音源
    [SerializeField] AudioSource bgmAudioSource = null;
    // BGMボリュームスライダー
    [SerializeField] Slider bgmVolumeSlider = null;

    // SEの音源
    [SerializeField] AudioSource seAudioSource = null;
    // SEボリュームスライダー
    [SerializeField] Slider seVolumeSlider = null;
    [SerializeField] SliderHelper sliderHelper = null;
    // テスト時に鳴らす音
    [SerializeField] AudioClip testAudioClip = null;

    // オプションボタン
    [SerializeField] Button optionButton = null;

    // -----------------------------------------------------------------
    // ウインドウを開く.
    // -----------------------------------------------------------------
    public async UniTask Open()
    {
        OptionWindowTransition.gameObject.SetActive(true);
        optionButton.interactable = false;
        await OptionWindowTransition.TransitionInWait();
    }

    // -----------------------------------------------------------------
    // ウインドウを閉じる.
    // -----------------------------------------------------------------
    public async UniTask Close()
    {
        await OptionWindowTransition.TransitionOutWait();
        optionButton.interactable = true;
        OptionWindowTransition.gameObject.SetActive(false);
    }

    public void OnBGMVolumeChanged(float bgmVolume)
    {
        bgmAudioSource.volume = bgmVolume;
        Debug.Log("現在のBGM音量は" + bgmVolume + "です。");
    }

    public void OnSEVolumeChanged(float seVolume)
    {

    }

    void Start()
    {
        sliderHelper.OnChangeValue.Subscribe(value => 
        {
            Debug.Log("スライダーの値: " + value);
            // SEの音量を変更
            seAudioSource.volume = value;
            // テスト音を再生
            seAudioSource.PlayOneShot(testAudioClip);
        });
    }

}
