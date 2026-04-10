using UnityEngine;
using UnityEngine.UI;
using System.Collections;
using System.Collections.Generic;
using Unity.Burst.CompilerServices;

public class LayerMenuController : MonoBehaviour
{
    [System.Serializable]
    public class ButtonGroup
    {
        public string groupName;
        public Transform parentTransform;  // ボタンをまとめている親オブジェクト
        public List<Button> buttons;       // このグループのボタンリスト
    }
    
    [SerializeField] private List<ButtonGroup> buttonGroups;
    [SerializeField] private float switchDuration = 0.5f;
    [SerializeField] private AnimationCurve switchCurve = AnimationCurve.EaseInOut(0, 0, 1, 1);
    
    private bool isSwitching = false;
    private int currentFrontGroupIndex = 0;
    private int frontRightPadding = 200;
    private int frontTopPadding = -150;
    private int backRightPadding = 300;
    private int backTopPadding = -250;

    
    void Start()
    {
        InitializeGroups();
        UpdateGroupLayers();
    }
    
    void InitializeGroups()
    {
        // 各グループの初期設定
        for (int i = 0; i < buttonGroups.Count; i++)
        {
            ButtonGroup group = buttonGroups[i];
            
            // 親にCanvasGroupを追加（まとめて制御するため）
            if (group.parentTransform.GetComponent<CanvasGroup>() == null)
            {
                group.parentTransform.gameObject.AddComponent<CanvasGroup>();
            }
            
            

            // 親にGraphicRaycasterを追加
            if (group.parentTransform.GetComponent<GraphicRaycaster>() == null)
            {
                GraphicRaycaster graphicRaycaster = group.parentTransform.gameObject.AddComponent<GraphicRaycaster>();
                graphicRaycaster.ignoreReversedGraphics = true;
            }
            
            // 各ボタンの設定
            foreach (Button button in group.buttons)
            {
                // 個別のCanvasGroupも追加（細かい制御用）
                if (button.GetComponent<CanvasGroup>() == null)
                {
                    button.gameObject.AddComponent<CanvasGroup>();
                }
            }
        }
    }
    
    public void SwitchToNextGroup()
    {
        if (isSwitching) return;
        
        int nextIndex = (currentFrontGroupIndex + 1) % buttonGroups.Count;
        StartCoroutine(SwitchGroupsCoroutine(nextIndex));
    }
    
    public void SwitchToPreviousGroup()
    {
        if (isSwitching) return;
        
        int prevIndex = (currentFrontGroupIndex - 1 + buttonGroups.Count) % buttonGroups.Count;
        StartCoroutine(SwitchGroupsCoroutine(prevIndex));
    }
    
    public void SwitchToGroup(int groupIndex)
    {
        if (isSwitching || groupIndex < 0 || groupIndex >= buttonGroups.Count) return;
        
        StartCoroutine(SwitchGroupsCoroutine(groupIndex));
    }
    
    IEnumerator SwitchGroupsCoroutine(int targetGroupIndex)
    {
        isSwitching = true;
        
        float elapsed = 0f;
        
        while (elapsed < switchDuration)
        {
            float t = elapsed / switchDuration;
            float curveValue = switchCurve.Evaluate(t);
            
            UpdateGroupTransition(curveValue, targetGroupIndex);
            
            elapsed += Time.deltaTime;
            yield return null;
        }
        
        // 最終状態に設定
        currentFrontGroupIndex = targetGroupIndex;
        UpdateGroupLayers();
        isSwitching = false;
    }
    
    void UpdateGroupTransition(float progress, int targetGroupIndex)
    {
        for (int i = 0; i < buttonGroups.Count; i++)
        {
            ButtonGroup group = buttonGroups[i];
            VerticalLayoutGroup position = group.parentTransform.GetComponent<VerticalLayoutGroup>();
            CanvasGroup canvasGroup = group.parentTransform.GetComponent<CanvasGroup>();
            
            bool isCurrentFront = (i == currentFrontGroupIndex);
            bool isTargetFront = (i == targetGroupIndex);

            if (isCurrentFront && !isTargetFront)
            {
                // 前面から背面へ
                group.parentTransform.SetSiblingIndex(0);

                RectOffset newPadding = new RectOffset(
                    position.padding.left,
                    Mathf.RoundToInt(Mathf.Lerp(frontRightPadding, backRightPadding, progress)), // right
                    Mathf.RoundToInt(Mathf.Lerp(frontTopPadding, backTopPadding, progress)),   // top
                    position.padding.bottom
                );
                position.padding = newPadding;

                canvasGroup.alpha = Mathf.Lerp(1f, 0.8f, progress);
                SetGroupInteractable(group, false);
                
                LayoutRebuilder.ForceRebuildLayoutImmediate(group.parentTransform as RectTransform);
            }
            else if (!isCurrentFront &&
             isTargetFront)
            {
                // 背面から前面へ
                group.parentTransform.SetSiblingIndex(1);

                RectOffset newPadding = new RectOffset(
                    position.padding.left,   // left
                    Mathf.RoundToInt(Mathf.Lerp(backRightPadding, frontRightPadding, progress)), // right
                    Mathf.RoundToInt(Mathf.Lerp(backTopPadding, frontTopPadding, progress)),   // top
                    position.padding.bottom  // bottom
                );
                position.padding = newPadding;

                canvasGroup.alpha = Mathf.Lerp(0.8f, 1f, progress);
                LayoutRebuilder.ForceRebuildLayoutImmediate(group.parentTransform as RectTransform);

                // アニメーション後半で操作可能にする
                SetGroupInteractable(group, progress > 0.5f);
            }
            else if (isCurrentFront && isTargetFront)
            {
                // 既に前面で変更なし
                group.parentTransform.SetSiblingIndex(1);
                position.padding.right = frontRightPadding;
                position.padding.top = frontTopPadding;
                canvasGroup.alpha = 1f;
                SetGroupInteractable(group, true);
            }
            else
            {
                // 背面のまま
                group.parentTransform.SetSiblingIndex(0);
                position.padding.right = backRightPadding;
                position.padding.top = backTopPadding;
                canvasGroup.alpha = 0.8f;
                SetGroupInteractable(group, false);
            }
        }
    }
    
    void UpdateGroupLayers()
    {
        for (int i = 0; i < buttonGroups.Count; i++)
        {
            ButtonGroup group = buttonGroups[i];
            VerticalLayoutGroup position = group.parentTransform.GetComponent<VerticalLayoutGroup>();
            CanvasGroup canvasGroup = group.parentTransform.GetComponent<CanvasGroup>();
            
            bool isFront = (i == currentFrontGroupIndex);

            // レイヤー設定
            int layer = isFront ? 1 : 0;
            group.parentTransform.SetSiblingIndex(layer);
            
            // 透明度設定
            canvasGroup.alpha = isFront ? 1f : 0.8f;

            // 位置設定
            position.padding.right = isFront ? frontRightPadding : backRightPadding;
            position.padding.top = isFront ? frontTopPadding : backTopPadding;
            
            // インタラクション設定
            SetGroupInteractable(group, isFront);
        }
    }
    
    void SetGroupInteractable(ButtonGroup group, bool interactable)
    {
        // 親のCanvasGroupで一括制御
        CanvasGroup parentCanvasGroup = group.parentTransform.GetComponent<CanvasGroup>();
        parentCanvasGroup.interactable = interactable;
        parentCanvasGroup.blocksRaycasts = interactable;
        
        // 個別ボタンでも制御（二重安全策）
        foreach (Button button in group.buttons)
        {
            button.interactable = interactable;
        }
    }

    
    
    // デバッグ用：現在の前面グループを取得
    public ButtonGroup GetCurrentFrontGroup()
    {
        return buttonGroups[currentFrontGroupIndex];
    }
    
    // デバッグ用：グループ名を取得
    public string GetCurrentFrontGroupName()
    {
        return buttonGroups[currentFrontGroupIndex].groupName;
    }
}