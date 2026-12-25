using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using Cysharp.Threading.Tasks;
using TMPro;

// ------------------------------------------------------------
/// 選択肢のボタン.
// ------------------------------------------------------------
public class SelectButton : MonoBehaviour
{
    // テキスト.
    [SerializeField] TextMeshProUGUI buttonText = null;
    // トランジション.
    [SerializeField] UITransition transition = null;
    // クリックイベント定義.
    public class ClickEvent : UnityEvent<int>{};
    // クリックイベント.
    public ClickEvent OnClicked = new ClickEvent();
    // ボタンインデックス.
    public int buttonIndex = 0;

    void Start()
    { 
    }

    // ------------------------------------------------------------
    // 作成時コール.
    // ------------------------------------------------------------
    public async UniTask OnCreated( string txt, int index, UnityAction<int> onClick )
    {
        transition.Canvas.alpha = 0;
        buttonText.text = txt;
        buttonIndex = index;
        OnClicked.AddListener( onClick );

        await transition.TransitionInWait();
    }

    // ------------------------------------------------------------
    // くじの演出で光らせる(少し大きくして、色を変える).
    // ------------------------------------------------------------
    UnityEngine.UI.Image image;
    Color normalColor = Color.white;
    bool colorSaved = false;

    public void SetHighlight( bool on )
    {
        if( image == null )
        {
            // ボタンの見た目(Button の Target Graphic)の色を変える.
            var button = GetComponentInChildren<UnityEngine.UI.Button>( true );
            image = button != null ? button.targetGraphic as UnityEngine.UI.Image : GetComponent<UnityEngine.UI.Image>();
        }
        if( image != null && colorSaved == false )
        {
            normalColor = image.color;
            colorSaved = true;
        }
        transform.localScale = on ? Vector3.one * 1.1f : Vector3.one;
        if( image != null ) image.color = on ? new Color( 1f, 0.85f, 0.3f, normalColor.a ) : normalColor;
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
        OnClicked.Invoke( buttonIndex );
    }
}