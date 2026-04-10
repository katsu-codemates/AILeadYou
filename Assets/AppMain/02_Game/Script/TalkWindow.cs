using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Cysharp.Threading.Tasks;
using TMPro;
using UnityEngine.UI;
using DG.Tweening;

// -----------------------------------------------------------------
// 会話ウインドウ.
// -----------------------------------------------------------------
public class TalkWindow : MonoBehaviour
{
    // 会話のトランジション.
    [SerializeField] UITransition talkWindowTransition = null;

    // キャラデータ.
    [SerializeField] CharacterData data = null;

    // 背景データ.
    [SerializeField] BackgroundData bgData = null;

    // 効果音データ.
    [SerializeField] SoundEffectData seData = null;

    // BGMデータ.
    [SerializeField] BGMData bgmData = null;

    // 名前のテキスト.
    [SerializeField] TextMeshProUGUI nameText = null;
    // 会話内容テキスト.
    [SerializeField] TextMeshProUGUI talkText = null;

    // 次ページへ表示画像.
    [SerializeField] Image nextArrow = null;

    // 左キャライメージ.
    [SerializeField] Image leftCharacterImage = null;
    // 真ん中キャライメージ.
    [SerializeField] Image centerCharacterImage = null;
    // 右キャライメージ.
    [SerializeField] Image rightCharacterImage = null;
    // 左キャラトランジション.
    [SerializeField] UITransition leftCharacterImageTransition = null;
    // 真ん中キャラトランジション.
    [SerializeField] UITransition centerCharacterImageTransition = null;
    // 右キャラトランジション.
    [SerializeField] UITransition rightCharacterImageTransition = null;
    // 背景イメージ.
    [SerializeField] Image bgImage = null;
    // 背景トランジション.
    [SerializeField] UITransition bgTransition = null;
    //  選択肢.
    [SerializeField] SelectButtonDialog selectButtonDialog = null;
    // 効果音.
    [SerializeField] AudioSource seAudioSource = null;
    // BGM.
    [SerializeField] AudioSource bgmAudioSouce = null;
    // BGMトランジション
    [SerializeField] SoundTransition bgmTransition = null;

    // 現在の左キャラ情報.
    string currentLeft = "";
    // 現在の真ん中キャラ情報.
    string currentCenter = "";
    // 現在の右キャラ情報.
    string currentRight = "";

    // 会話パラメータリスト.
    [SerializeField] public List<StoryData> Talks = new List<StoryData>();

    // 次へフラグ.
    bool goToNextPage = false;
    // 次へ行けるフラグ.
    bool currentPageCompleted = false;
    // スキップフラグ.
    bool isSkip = false;


    void Awake()
    {
        SetCharacter(null).Forget();
        talkWindowTransition.gameObject.SetActive(false);
    }

    // -----------------------------------------------------------------
    // ウインドウを開く.
    // -----------------------------------------------------------------
    public async UniTask Open(string initName = "", string initText = "")
    {
        SetCharacter(null).Forget();
        nameText.text = initName;
        talkText.text = initText;
        nextArrow.gameObject.SetActive(false);
        talkWindowTransition.gameObject.SetActive(true);
        await talkWindowTransition.TransitionInWait();
    }

    // -----------------------------------------------------------------
    // ウインドウを閉じる.
    // -----------------------------------------------------------------
    public async UniTask Close()
    {
        await talkWindowTransition.TransitionOutWait();
        talkWindowTransition.gameObject.SetActive(false);
    }

    // 色替え用追加部分. ********
    bool isInTag = false;
    string tagStrings = "";
    // *************************

    // -----------------------------------------------------------------
    // 会話の開始.
    // -----------------------------------------------------------------
    public async UniTask<List<int>> TalkStart(List<StoryData> talkList, float wordInterval = 0.1f)
    {
        try
        {
            currentLeft = "";
            currentCenter = "";
            currentRight = "";


            List<int> responseList = new List<int>();

            foreach (var talk in talkList)
            {

                if (string.IsNullOrEmpty(talk.Place) == false)
                {
                    await SetBg(talk.Place, false);
                }
                if (string.IsNullOrEmpty(talk.BGM) == false)
                {
                    await SetBGM(talk.BGM, false);
                }
                // 選択肢の場合.
                if (talk.Name == "30")
                {
                    goToNextPage = false;
                    currentPageCompleted = false;
                    isSkip = false;
                    nextArrow.gameObject.SetActive(false);
                    SetCharacter(talk).Forget();

                    string[] arr = talk.Talk.Split(','); // 文字列を「,」で分割

                    var res = await selectButtonDialog.CreateButtons(true, arr);

                    Debug.Log("Response = " + res);
                    responseList.Add(res);

                    goToNextPage = true;
                }
                else
                {
                    Debug.Log(talk.Name + " / " + data.GetCharacterName(talk.Name));
                    nameText.text = data.GetCharacterName(talk.Name);
                    talkText.text = "";
                    goToNextPage = false;
                    currentPageCompleted = false;
                    isSkip = false;
                    nextArrow.gameObject.SetActive(false);
                    await SetCharacter(talk);

                    // エフェクトの実行
                    ExecuteEffect(talk.Effect);

                    // 効果音の実行
                    ExecuteSoundEffect(talk.soundEffect);


                    // await UniTask.Delay((int)(0.5f * 1000f), cancellationToken: this.gameObject.GetCancellationTokenOnDestroy());

                    foreach (char word in talk.Talk)
                    {
                        // 色替え用追加部分. *****************
                        bool isCloseTag = false;
                        if (word.ToString() == "<")
                        {
                            Debug.Log("< です。");
                            isInTag = true;
                        }
                        else if (word.ToString() == ">")
                        {
                            Debug.Log("> です。");
                            isInTag = false;
                            isCloseTag = true;
                        }


                        if (isInTag == false && isCloseTag == false && string.IsNullOrEmpty(tagStrings) == false)
                        {
                            var _word = tagStrings + word;
                            talkText.text += _word;
                            tagStrings = "";
                        }
                        else if (isInTag == true || isCloseTag == true)
                        {
                            tagStrings += word;
                            Debug.Log("Tab内です。");
                            continue;
                        }
                        else
                        {
                            talkText.text += word;
                        }
                        // ********************************
                        // 下の文字追加処理をコメントアウト.
                        // talkText.text += word;
                        // ********************************
                        if (Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl))
                        {
                            isSkip = true;
                            goToNextPage = true;
                        }
                        await UniTask.Delay((int)(wordInterval * 1000f), cancellationToken: this.gameObject.GetCancellationTokenOnDestroy());

                        if (Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl))
                        {
                            isSkip = true;
                            goToNextPage = true;
                        }
                        if (isSkip == true)
                        {
                            talkText.text = talk.Talk;
                            break;
                        }
                    }
                }

                currentPageCompleted = true;
                nextArrow.gameObject.SetActive(true);
                await UniTask.WaitUntil(() => goToNextPage == true, cancellationToken: this.gameObject.GetCancellationTokenOnDestroy());
            }

            return responseList;
        }
        catch (System.OperationCanceledException e)
        {
            Debug.Log("TalkStart キャンセル。");
            throw e;
        }
    }

    // -----------------------------------------------------------------
    // エフェクトの実行.
    // -----------------------------------------------------------------
    void ExecuteEffect(string effectString)
    {
        var effectParam = EffectData.ParseEffectString(effectString);

        if (effectParam.Effect == EffectData.EffectType.None || effectParam.Position == EffectData.PositionType.None)
        {
            return;
        }

        RectTransform targetTransform = GetCharacterTransform(effectParam.Position);
        if (targetTransform == null)
        {
            Debug.LogWarning($"エフェクト対象のキャラクターが見つかりません: {effectParam.Position}");
            return;
        }
        Debug.Log("演出実行:" + effectString);
        switch (effectParam.Effect)
        {
            case EffectData.EffectType.Jump:
                ExecuteJumpEffect(targetTransform);
                break;
            case EffectData.EffectType.Shake:
                ExecuteShakeEffect(targetTransform);
                break;
        }

    }

    // -----------------------------------------------------------------
    // ジャンプエフェクトの実行.
    // -----------------------------------------------------------------
    void ExecuteJumpEffect(RectTransform target)
    {
        Vector3 originalPosition = target.anchoredPosition;

        Sequence jumpSequence = DOTween.Sequence();
        jumpSequence
            .Append(target.DOAnchorPosY(originalPosition.y + EffectData.JUMP_HEIGHT, EffectData.EFFECT_DURATION / 4))
            .Append(target.DOAnchorPosY(originalPosition.y, EffectData.EFFECT_DURATION / 4))
            .Append(target.DOAnchorPosY(originalPosition.y + EffectData.JUMP_HEIGHT, EffectData.EFFECT_DURATION / 4))
            .Append(target.DOAnchorPosY(originalPosition.y, EffectData.EFFECT_DURATION / 4))
            .SetLink(target.gameObject);

    }

    // -----------------------------------------------------------------
    // シェイクエフェクトの実行.
    // -----------------------------------------------------------------
    void ExecuteShakeEffect(RectTransform target)
    {
        Vector3 originalPosition = target.anchoredPosition;

        Sequence shakeSequence = DOTween.Sequence();
        shakeSequence
            .Append(target.DOAnchorPosX(originalPosition.x + EffectData.SHAKE_DISTANCE, EffectData.EFFECT_DURATION / 4))
            .Append(target.DOAnchorPosX(originalPosition.x - EffectData.SHAKE_DISTANCE, EffectData.EFFECT_DURATION / 4))
            .Append(target.DOAnchorPosX(originalPosition.x + EffectData.SHAKE_DISTANCE, EffectData.EFFECT_DURATION / 4))
            .Append(target.DOAnchorPosX(originalPosition.x, EffectData.EFFECT_DURATION / 4))
            .SetLink(target.gameObject);

    }

    // -----------------------------------------------------------------
    // ポジションに対応するキャラクターのRectTransformを取得.
    // -----------------------------------------------------------------
    RectTransform GetCharacterTransform(EffectData.PositionType position)
    {
        switch (position)
        {
            case EffectData.PositionType.Left:
                return leftCharacterImage.rectTransform;
            case EffectData.PositionType.Center:
                return centerCharacterImage.rectTransform;
            case EffectData.PositionType.Right:
                return rightCharacterImage.rectTransform;
            default:
                return null;
        }
    }

    // -----------------------------------------------------------------
    // 効果音の実行.
    // -----------------------------------------------------------------
    void ExecuteSoundEffect(string soundEffectString)
    {
        var se = seData.GetAudioClip(soundEffectString);

        if (soundEffectString == "")
        {
            return;
        }

        Debug.Log("効果音実行:" + soundEffectString);
        seAudioSource.clip = se;
        seAudioSource.Play();
    }

    void Update()
    {

    }

    // -----------------------------------------------------------------
    // 次へボタンクリックコールバック.
    // -----------------------------------------------------------------
    public void OnNextButtonClicked()
    {
        if (currentPageCompleted == true) goToNextPage = true;
        else isSkip = true;
    }

    // -----------------------------------------------------------------
    // キャラ画像の設定.
    // -----------------------------------------------------------------
    async UniTask SetCharacter(StoryData storyData)
    {
        // Nullならすべて消す.
        if (storyData == null)
        {
            leftCharacterImage.gameObject.SetActive(false);
            centerCharacterImage.gameObject.SetActive(false);
            rightCharacterImage.gameObject.SetActive(false);
            return;
        }

        try
        {
            var tasks = new List<UniTask>();
            bool hideLeft = false;
            bool hideCenter = false;
            bool hideRight = false;
            string currentTalkingCharacter = storyData.Name;

            // 左キャラ設定.

            if (currentLeft != storyData.Left)
            {
                if (string.IsNullOrEmpty(storyData.Left) == true)
                {

                }
                else if (storyData.Left == "0|None")
                {
                    tasks.Add(leftCharacterImageTransition.TransitionOutWait());
                    hideLeft = true;
                    currentLeft = storyData.Left;
                }
                else
                {
                    var img = data.GetCharacterSprite(storyData.Left);
                    leftCharacterImage.sprite = img;
                    leftCharacterImage.gameObject.SetActive(true);
                    leftCharacterImage.SetNativeSize();
                    tasks.Add(leftCharacterImageTransition.TransitionInWait());
                    currentLeft = storyData.Left;
                }

            }
            else
            {

            }

            string currentLeftCharacter = currentLeft.Split('|')[0];
            if (currentLeftCharacter == currentTalkingCharacter)
            {
                leftCharacterImage.color = Color.white;
            }
            else
            {
                leftCharacterImage.color = Color.gray;
            }



            // 真ん中キャラ設定.
            if (currentCenter != storyData.Center)
            {
                if (string.IsNullOrEmpty(storyData.Center) == true)
                {

                }
                else if (storyData.Center == "0|None")
                {
                    tasks.Add(centerCharacterImageTransition.TransitionOutWait());
                    hideCenter = true;
                    currentCenter = storyData.Center;
                }
                else
                {
                    var img = data.GetCharacterSprite(storyData.Center);
                    centerCharacterImage.sprite = img;
                    centerCharacterImage.gameObject.SetActive(true);
                    centerCharacterImage.SetNativeSize();
                    tasks.Add(centerCharacterImageTransition.TransitionInWait());

                    currentCenter = storyData.Center;
                }

            }
            else
            {

            }

            string currentCenterCharacter = currentCenter.Split('|')[0];
            if (currentCenterCharacter == currentTalkingCharacter)
            {
                centerCharacterImage.color = Color.white;
            }
            else
            {
                centerCharacterImage.color = Color.gray;
            }

            // 右キャラ設定.
            if (currentRight != storyData.Right)
            {
                if (string.IsNullOrEmpty(storyData.Right) == true)
                {

                }
                else if (storyData.Right == "0|None")
                {
                    tasks.Add(rightCharacterImageTransition.TransitionOutWait());
                    hideRight = true;

                    currentRight = storyData.Right;
                }
                else
                {
                    var img = data.GetCharacterSprite(storyData.Right);
                    rightCharacterImage.sprite = img;
                    rightCharacterImage.gameObject.SetActive(true);
                    rightCharacterImage.SetNativeSize();
                    tasks.Add(rightCharacterImageTransition.TransitionInWait());

                    currentRight = storyData.Right;
                }

            }
            else
            {

            }

            string currentRightCharacter = currentRight.Split('|')[0];
            if (currentRightCharacter == currentTalkingCharacter)
            {
                rightCharacterImage.color = Color.white;
            }
            else
            {
                rightCharacterImage.color = Color.gray;
            }

            // 待機.
            await UniTask.WhenAll(tasks);

            // 消したいキャラを消す.
            if (hideLeft == true) leftCharacterImage.gameObject.SetActive(false);
            if (hideCenter == true) centerCharacterImage.gameObject.SetActive(false);
            if (hideRight == true) rightCharacterImage.gameObject.SetActive(false);

        }
        catch (System.OperationCanceledException e)
        {
            Debug.Log("SetCharactor キャンセル。");
            throw e;
        }
    }

    // -----------------------------------------------------------------
    // 背景の設定.
    // -----------------------------------------------------------------
    public async UniTask SetBg(string place, bool isImmediate)
    {
        var sp = bgData.GetSprite(place);
        bgTransition.gameObject.SetActive(true);

        var currentBg = bgImage.sprite.name;
        if (currentBg == sp.name)
        {
            Debug.Log("同じ背景なので変更をスキップします。");
            return;
        }

        if (isImmediate == false)
        {
            try
            {
                await bgTransition.TransitionOutWait();
                bgImage.sprite = sp;
                await bgTransition.TransitionInWait();
            }
            catch (System.OperationCanceledException e)
            {
                Debug.Log("SetBg キャンセル。");
                throw e;
            }
        }
        else
        {
            bgImage.sprite = sp;
        }
    }

    // -----------------------------------------------------------------
    // BGMの設定.
    // -----------------------------------------------------------------
    public async UniTask SetBGM(string bgmString, bool isImmediate)
    {
        try
        {
            // 空文字列チェック
            if (string.IsNullOrEmpty(bgmString))
            {
                Debug.LogWarning("BGM文字列が空です。");
                return;
            }

            // AudioSourceのnullチェック
            if (bgmAudioSouce == null)
            {
                Debug.LogError("BGM AudioSourceが設定されていません。");
                return;
            }

            Debug.Log("BGM読み込み開始: " + bgmString);

            // BGMデータ取得を非同期で実行
            AudioClip bgm = null;
            await UniTask.RunOnThreadPool(() =>
            {
                bgm = bgmData.GetBGM(bgmString);
            });

            if (bgm == null)
            {
                Debug.LogError($"BGMが見つかりません: {bgmString}");
                return;
            }

            Debug.Log("BGM読み込み完了: " + bgmString);

            // 現在のBGM比較を修正
            string currentBGMName = bgmAudioSouce.clip != null ? bgmAudioSouce.clip.name : "";
            if (currentBGMName == bgm.name)
            {
                Debug.Log("同じBGMなので変更をスキップします。");
                return;
            }

            // 現在のBGMを停止
            if (bgmAudioSouce.isPlaying)
            {
                bgmAudioSouce.Stop();
            }

            if (isImmediate == false)
            {
                try
                {

                    // AudioClipを設定
                    await UniTask.SwitchToMainThread();
                    bgmAudioSouce.clip = bgm;
                    await UniTask.NextFrame();

                }
                catch (System.OperationCanceledException e)
                {
                    Debug.Log("SetBGM キャンセル。");
                    throw e;
                }
            }
            else
            {
                await UniTask.SwitchToMainThread();
                bgmAudioSouce.clip = bgm;
                await UniTask.NextFrame();
            }

            // BGM再生
            if (bgmAudioSouce.clip != null)
            {
                bgmAudioSouce.Play();
                Debug.Log("BGM再生開始: " + bgmString);
            }
            else
            {
                Debug.LogError("BGMクリップの設定に失敗しました。");
            }
        }
        catch (System.Exception e)
        {
            Debug.LogError($"SetBGMでエラーが発生しました: {e.Message}");
            Debug.LogError($"スタックトレース: {e.StackTrace}");
            throw;
        }
    }
}