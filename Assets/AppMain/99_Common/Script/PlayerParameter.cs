using System;
using UnityEngine;
using TMPro;
using AILeadYou.GameData;

/// <summary>
/// プレイヤーの育成パラメータを管理するクラス
/// 話題パラメータ（合計100固定）と基本パラメータ（0-200）を管理
/// </summary>
[System.Serializable]
public class PlayerParameter : MonoBehaviour
{
    #region パラメータ変更イベント

    /// <summary>
    /// パラメータが変更された時に呼び出されるイベント
    /// 演出システムで使用可能
    /// </summary>
    public static event Action<string, float, float> OnParameterChanged; // パラメータ名, 変更前の値, 変更後の値
    
    /// <summary>
    /// 話題パラメータが変更された時に呼び出されるイベント
    /// 話題パラメータは合計が100になるよう自動調整されるため、複数パラメータの変更を通知
    /// </summary>
    public static event Action OnTopicParametersChanged;
    
    #endregion
    
    #region 話題パラメータ（合計100固定）
    
    [Header("話題パラメータ（合計100）")]
    [SerializeField, Range(0f, 100f)]
    private float entertainment = 25f; // エンターテイメント
    
    [SerializeField, Range(0f, 100f)]
    private float incident = 25f; // 事件・事故
    
    [SerializeField, Range(0f, 100f)]
    private float politics = 25f; // 政治
    
    [SerializeField, Range(0f, 100f)]
    private float technology = 25f; // テクノロジー

    // 話題パラメータのプロパティ（外部からの読み取り専用）
    public float Entertainment => entertainment;
    public float Incident => incident;
    public float Politics => politics;
    public float Technology => technology;
    
    bool isEntertainmentChanged = false;
    bool isIncidentChanged = false;
    bool isPoliticsChanged = false;
    bool isTechnologyChanged = false;
    
    #endregion

    #region 基本パラメータ（0-200）

    [Header("基本パラメータ（0-200）")]
    [SerializeField, Range(0f, 200f)]
    private float appearance = 0f; // 魅力
    
    [SerializeField, Range(0f, 200f)]
    private float toughness = 0f; // 度胸
    
    [SerializeField, Range(0f, 200f)]
    private float kindness = 0f; // 優しさ
    
    [SerializeField, Range(0f, 200f)]
    private float intelligence = 0f; // 器用さ
    
    [SerializeField, Range(0f, 200f)]
    private float stress = 0f; // ストレス
    
    [SerializeField, Range(0f, 200f)]
    private float addiction = 0f; // スマホ依存度
    
    // 基本パラメータのプロパティ（外部からの読み取り専用）
    public float Appearance => appearance;
    public float Toughness => toughness;
    public float Kindness => kindness;
    public float Intelligence => intelligence;
    public float Stress => stress;
    public float Addiction => addiction;

    [Header("各ステータスのテキスト")]
    [SerializeField] TextMeshProUGUI entertainmentText = null;
    [SerializeField] TextMeshProUGUI incidentText = null;
    [SerializeField] TextMeshProUGUI politicsText = null;
    [SerializeField] TextMeshProUGUI technologyText = null;
    [SerializeField] TextMeshProUGUI appearanceText = null;
    [SerializeField] TextMeshProUGUI toughnessText = null;
    [SerializeField] TextMeshProUGUI kindnessText = null;
    [SerializeField] TextMeshProUGUI intelligenceText = null;
    [SerializeField] TextMeshProUGUI stressText = null;
    [SerializeField] TextMeshProUGUI addictionText = null;

    
    #endregion

    #region 初期化

    void Start()
    {
        // ゲーム開始時の初期化
        // InitializeParameters();
    }
    
    /// <summary>
    /// パラメータを初期値に設定
    /// 話題パラメータ：各25（合計100）
    /// 基本パラメータ：すべて0
    /// </summary>
    public void InitializeParameters()
    {
        // // 話題パラメータの初期化（各25）
        // entertainment = 25f;
        // incident = 25f;
        // politics = 25f;
        // technology = 25f;
        
        // // 基本パラメータの初期化（すべて0）
        // appearance = 0f;
        // toughness = 0f;
        // kindness = 0f;
        // intelligence = 0f;
        // stress = 0f;
        // addiction = 0f;

        // 初期値の反映
        entertainmentText.text = entertainment.ToString("F1");
        incidentText.text = incident.ToString("F1");
        politicsText.text = politics.ToString("F1");
        technologyText.text = technology.ToString("F1");
        appearanceText.text = appearance.ToString();
        toughnessText.text = toughness.ToString();
        kindnessText.text = kindness.ToString();
        intelligenceText.text = intelligence.ToString();
        stressText.text = stress.ToString();
        addictionText.text = addiction.ToString();

        // Debug.Log("パラメータを初期値に設定しました");
    }

    #endregion

    #region 話題パラメータの操作メソッド

    /// <summary>
    /// エンターテイメントパラメータを増加
    /// 他の話題パラメータは自動的に調整されて合計100を維持
    /// </summary>
    /// <param name="value">増加量</param>
    public void IncreaseEntertainment(float value)
    {
        if (value <= 0) return;
        // if (isRondom == true)
        // {
            
        // }

        float oldValue = entertainment;
        isEntertainmentChanged = true;
        ChangeTopicParameter(ref entertainment, value, true);
        OnParameterChanged?.Invoke("Entertainment", oldValue, entertainment);

        Debug.Log("芸能・エンタメ　" + value + "増加、現在値" + entertainment);
    }

    /// <summary>
    /// エンターテイメントパラメータを減少
    /// </summary>
    /// <param name="value">減少量</param>
    public void DecreaseEntertainment(float value)
    {
        if (value <= 0) return;

        float oldValue = entertainment;
        isEntertainmentChanged = true;
        ChangeTopicParameter(ref entertainment, value, false);
        OnParameterChanged?.Invoke("Entertainment", oldValue, entertainment);
        

        Debug.Log("芸能・エンタメ　" + value + "減少、現在値" + entertainment);
    }

    /// <summary>
    /// 事件パラメータを増加
    /// </summary>
    /// <param name="value">増加量</param>
    public void IncreaseIncident(float value)
    {
        if (value <= 0) return;

        float oldValue = incident;
        isIncidentChanged = true;
        ChangeTopicParameter(ref incident, value, true);
        OnParameterChanged?.Invoke("Incident", oldValue, incident);
        

        Debug.Log("事件・事故　" + value + "増加、現在値" + incident);
    }

    /// <summary>
    /// 事件パラメータを減少
    /// </summary>
    /// <param name="value">減少量</param>
    public void DecreaseIncident(float value)
    {
        if (value <= 0) return;

        float oldValue = incident;
        isIncidentChanged = true;
        ChangeTopicParameter(ref incident, value, false);
        OnParameterChanged?.Invoke("Incident", oldValue, incident);
        

        Debug.Log("事件・事故　" + value + "減少、現在値" + incident);
    }

    /// <summary>
    /// 政治パラメータを増加
    /// </summary>
    /// <param name="value">増加量</param>
    public void IncreasePolitics(float value)
    {
        if (value <= 0) return;

        float oldValue = politics;
        isPoliticsChanged = true;
        ChangeTopicParameter(ref politics, value, true);
        OnParameterChanged?.Invoke("Politics", oldValue, politics);
        

        Debug.Log("政治・経済　" + value + "増加、現在値" + politics);
    }

    /// <summary>
    /// 政治パラメータを減少
    /// </summary>
    /// <param name="value">減少量</param>
    public void DecreasePolitics(float value)
    {
        if (value <= 0) return;

        float oldValue = politics;
        isPoliticsChanged = true;
        ChangeTopicParameter(ref politics, value, false);
        OnParameterChanged?.Invoke("Politics", oldValue, politics);
        

        Debug.Log("政治・経済　" + value + "減少、現在値" + politics);
    }

    /// <summary>
    /// テクノロジーパラメータを増加
    /// </summary>
    /// <param name="value">増加量</param>
    public void IncreaseTechnology(float value)
    {
        if (value <= 0) return;

        float oldValue = technology;
        isTechnologyChanged = true;
        ChangeTopicParameter(ref technology, value, true);
        OnParameterChanged?.Invoke("Technology", oldValue, technology);
        

        Debug.Log("テクノロジー　" + value + "増加、現在値" + technology);
    }

    /// <summary>
    /// テクノロジーパラメータを減少
    /// </summary>
    /// <param name="value">減少量</param>
    public void DecreaseTechnology(float value)
    {
        if (value <= 0) return;

        float oldValue = technology;
        isTechnologyChanged = true;
        ChangeTopicParameter(ref technology, value, false);
        OnParameterChanged?.Invoke("Technology", oldValue, technology);
        

        Debug.Log("テクノロジー　" + value + "減少、現在値" + technology);
    }

    /// <summary>
    /// 話題パラメータの変更処理（内部メソッド）
    /// 合計100を維持するため、他のパラメータを比例配分で調整
    /// </summary>
    /// <param name="targetParameter">変更対象のパラメータ</param>
    /// <param name="value">変更量</param>
    /// <param name="isIncrease">増加かどうか</param>
    private void ChangeTopicParameter(ref float targetParameter, float value, bool isIncrease)
    {
        float oldValue = targetParameter;

        if (isIncrease)
        {
            // 増加処理：上限100まで
            targetParameter = Mathf.Min(100f, targetParameter + value);
        }
        else
        {
            // 減少処理：下限0まで
            targetParameter = Mathf.Max(0f, targetParameter - value);
        }

        // 実際の変更量を計算
        float actualChange = targetParameter - oldValue;

        // 他の3つのパラメータを調整して合計100を維持
        if (Mathf.Abs(actualChange) > 0.01f) // 変更があった場合のみ調整
        {
            AdjustOtherTopicParameters(targetParameter, actualChange);
            OnTopicParametersChanged?.Invoke(); // 話題パラメータ変更イベント発火
        }

        string visibleParameter = "F1";
        entertainmentText.text = entertainment.ToString(visibleParameter);
        incidentText.text = incident.ToString(visibleParameter);
        politicsText.text = politics.ToString(visibleParameter);
        technologyText.text = technology.ToString(visibleParameter);
    }
    
    /// <summary>
    /// 指定されたパラメータ以外の話題パラメータを調整して合計100を維持
    /// </summary>
    /// <param name="changedParameter">変更されたパラメータの値</param>
    /// <param name="change">変更量</param>
    private void AdjustOtherTopicParameters(float changedParameter, float change)
    {
        // 変更されたパラメータ以外の合計を計算
        float otherTotal = 100f - changedParameter;
        
        // 現在の他のパラメータの合計
        float currentOtherTotal = 0f;
               
        if (!isEntertainmentChanged) currentOtherTotal += entertainment;
        if (!isIncidentChanged) currentOtherTotal += incident;
        if (!isPoliticsChanged) currentOtherTotal += politics;
        if (!isTechnologyChanged) currentOtherTotal += technology;
        
        // 比例配分で調整（0除算を防ぐ）
        if (currentOtherTotal > 0.001f)
        {
            float ratio = otherTotal / currentOtherTotal;
            
            if (!isEntertainmentChanged) entertainment = entertainment * ratio;
            if (!isIncidentChanged) incident = incident * ratio;
            if (!isPoliticsChanged) politics = politics * ratio;
            if (!isTechnologyChanged) technology = technology * ratio;
        }
        else
        {
            // 他のパラメータがすべて0の場合、0を代入
            if (!isEntertainmentChanged) entertainment = 0;
            if (!isIncidentChanged) incident = 0;
            if (!isPoliticsChanged) politics = 0;
            if (!isTechnologyChanged) technology = 0;
        }

        isEntertainmentChanged = false;
        isIncidentChanged = false;
        isPoliticsChanged = false;
        isTechnologyChanged = false;
    }

    

    #endregion

    #region 基本パラメータの操作メソッド

    /// <summary>
    /// 魅力パラメータを増加（上限200）
    /// </summary>
    /// <param name="value">増加量</param>
    public void IncreaseAppearance(float value)
    {
        if (value <= 0) return;

        float oldValue = appearance;
        appearance = Mathf.Min(200f, appearance + value);
        OnParameterChanged?.Invoke("Appearance", oldValue, appearance);
        appearanceText.text = appearance.ToString();
        Debug.Log("魅力　" + value + "増加、現在値" + appearance);
    }

    /// <summary>
    /// 魅力パラメータを減少（下限0）
    /// </summary>
    /// <param name="value">減少量</param>
    public void DecreaseAppearance(float value)
    {
        if (value <= 0) return;

        float oldValue = appearance;
        appearance = Mathf.Max(0f, appearance - value);
        OnParameterChanged?.Invoke("Appearance", oldValue, appearance);
        appearanceText.text = appearance.ToString();
        Debug.Log("魅力　" + value + "減少、現在値" + appearance);
    }

    /// <summary>
    /// 度胸パラメータを増加（上限200）
    /// </summary>
    /// <param name="value">増加量</param>
    public void IncreaseToughness(float value)
    {
        if (value <= 0) return;

        float oldValue = toughness;
        toughness = Mathf.Min(200f, toughness + value);
        OnParameterChanged?.Invoke("Toughness", oldValue, toughness);
        toughnessText.text = toughness.ToString();
        Debug.Log("度胸　" + value + "増加、現在値" + toughness);
    }

    /// <summary>
    /// 度胸パラメータを減少（下限0）
    /// </summary>
    /// <param name="value">減少量</param>
    public void DecreaseToughness(float value)
    {
        if (value <= 0) return;

        float oldValue = toughness;
        toughness = Mathf.Max(0f, toughness - value);
        OnParameterChanged?.Invoke("Toughness", oldValue, toughness);
        toughnessText.text = toughness.ToString();
        Debug.Log("度胸　" + value + "減少、現在値" + toughness);
    }

    /// <summary>
    /// 優しさパラメータを増加（上限200）
    /// </summary>
    /// <param name="value">増加量</param>
    public void IncreaseKindness(float value)
    {
        if (value <= 0) return;

        float oldValue = kindness;
        kindness = Mathf.Min(200f, kindness + value);
        OnParameterChanged?.Invoke("Kindness", oldValue, kindness);
        kindnessText.text = kindness.ToString();
        Debug.Log("優しさ　" + value + "増加、現在値" + kindness);
    }

    /// <summary>
    /// 優しさパラメータを減少（下限0）
    /// </summary>
    /// <param name="value">減少量</param>
    public void DecreaseKindness(float value)
    {
        if (value <= 0) return;

        float oldValue = kindness;
        kindness = Mathf.Max(0f, kindness - value);
        OnParameterChanged?.Invoke("Kindness", oldValue, kindness);
        kindnessText.text = kindness.ToString();
        Debug.Log("優しさ　" + value + "減少、現在値" + kindness);
    }

    /// <summary>
    /// 器用さパラメータを増加（上限200）
    /// </summary>
    /// <param name="value">増加量</param>
    public void IncreaseIntelligence(float value)
    {
        if (value <= 0) return;

        float oldValue = intelligence;
        intelligence = Mathf.Min(200f, intelligence + value);
        OnParameterChanged?.Invoke("Intelligence", oldValue, intelligence);
        intelligenceText.text = intelligence.ToString();
        Debug.Log("器用さ　" + value + "増加、現在値" + intelligence);
    }

    /// <summary>
    /// 器用さパラメータを減少（下限0）
    /// </summary>
    /// <param name="value">減少量</param>
    public void DecreaseIntelligence(float value)
    {
        if (value <= 0) return;

        float oldValue = intelligence;
        intelligence = Mathf.Max(0f, intelligence - value);
        OnParameterChanged?.Invoke("Intelligence", oldValue, intelligence);
        intelligenceText.text = intelligence.ToString();
        Debug.Log("器用さ　" + value + "減少、現在値" + intelligence);
    }

    /// <summary>
    /// ストレスパラメータを増加（上限200）
    /// </summary>
    /// <param name="value">増加量</param>
    public void IncreaseStress(float value)
    {
        if (value <= 0) return;

        float oldValue = stress;
        stress = Mathf.Min(200f, stress + value);
        OnParameterChanged?.Invoke("Stress", oldValue, stress);
        stressText.text = stress.ToString();
        Debug.Log("ストレス　" + value + "増加、現在値" + stress);
    }

    /// <summary>
    /// ストレスパラメータを減少（下限0）
    /// </summary>
    /// <param name="value">減少量</param>
    public void DecreaseStress(float value)
    {
        if (value <= 0) return;

        float oldValue = stress;
        stress = Mathf.Max(0f, stress - value);
        OnParameterChanged?.Invoke("Stress", oldValue, stress);
        stressText.text = stress.ToString();
        Debug.Log("ストレス　" + value + "減少、現在値" + stress);
    }

    /// <summary>
    /// 依存度パラメータを増加（上限200）
    /// </summary>
    /// <param name="value">増加量</param>
    public void IncreaseAddiction(float value)
    {
        if (value <= 0) return;

        float oldValue = addiction;
        addiction = Mathf.Min(200f, addiction + value);
        OnParameterChanged?.Invoke("Addiction", oldValue, addiction);
        addictionText.text = addiction.ToString();
        Debug.Log("スマホ依存度　" + value + "増加、現在値" + addiction);
    }

    /// <summary>
    /// 依存度パラメータを減少（下限0）
    /// </summary>
    /// <param name="value">減少量</param>
    public void DecreaseAddiction(float value)
    {
        if (value <= 0) return;

        float oldValue = addiction;
        addiction = Mathf.Max(0f, addiction - value);
        OnParameterChanged?.Invoke("Addiction", oldValue, addiction);
        addictionText.text = addiction.ToString();
        Debug.Log("スマホ依存度　" + value + "減少、現在値" + addiction);
    }
    
    #endregion
    
    #region セーブ・ロード機能
    
    /// <summary>
    /// ゲームの状態(GameState)からパラメータを読み込む.
    /// </summary>
    /// <returns>読み込み成功かどうか</returns>
    public bool LoadParameters(GameState state)
    {
        try
        {            
            // パラメータを復元(GameState側で 0〜上限 に収めてある)
            entertainment = state.GetParameter(ParameterId.Entertainment);
            incident = state.GetParameter(ParameterId.Incident);
            politics = state.GetParameter(ParameterId.Politics);
            technology = state.GetParameter(ParameterId.Technology);
            
            appearance = state.GetParameter(ParameterId.Appearance);
            toughness = state.GetParameter(ParameterId.Toughness);
            kindness = state.GetParameter(ParameterId.Kindness);
            intelligence = state.GetParameter(ParameterId.Intelligence);
            stress = state.GetParameter(ParameterId.Stress);
            addiction = state.GetParameter(ParameterId.Addiction);
            
            // 話題パラメータの合計が100になるよう調整
            float topicTotal = entertainment + incident + politics + technology;
            if (Mathf.Abs(topicTotal - 100f) > 0.01f)
            {
                Debug.LogWarning($"話題パラメータの合計が100ではありません ({topicTotal})。調整します。");

                if (topicTotal > 0)
                {
                    float ratio = 100f / topicTotal;
                    entertainment *= ratio;
                    incident *= ratio;
                    politics *= ratio;
                    technology *= ratio;
                }
                else
                {
                    // すべて0の場合は初期値に戻す
                    entertainment = incident = politics = technology = 25f;
                }
            }

            InitializeParameters();
            
            return true;
        }
        catch (System.Exception e)
        {
            Debug.LogError($"パラメータの読み込みに失敗しました: {e.Message}");
            return false;
        }
    }

    /// <summary>
    /// 今のパラメータをゲームの状態(GameState)に書き込む(セーブの前に呼ぶ).
    /// </summary>
    public void SaveParameters(GameState state)
    {
        state.SetParameter(ParameterId.Entertainment, entertainment);
        state.SetParameter(ParameterId.Incident, incident);
        state.SetParameter(ParameterId.Politics, politics);
        state.SetParameter(ParameterId.Technology, technology);
        state.SetParameter(ParameterId.Appearance, appearance);
        state.SetParameter(ParameterId.Toughness, toughness);
        state.SetParameter(ParameterId.Kindness, kindness);
        state.SetParameter(ParameterId.Intelligence, intelligence);
        state.SetParameter(ParameterId.Stress, stress);
        state.SetParameter(ParameterId.Addiction, addiction);
    }
    #endregion
    
    #region デバッグ・ユーティリティ
    
    /// <summary>
    /// 現在のパラメータ状態をログに出力（デバッグ用）
    /// </summary>
    public void DebugLogCurrentParameters()
    {
        Debug.Log("=== 現在のパラメータ状態 ===");
        Debug.Log($"話題パラメータ（合計: {entertainment + incident + politics + technology:F1}）:");
        Debug.Log($"  Entertainment: {entertainment:F1}");
        Debug.Log($"  Incident: {incident:F1}");
        Debug.Log($"  Politics: {politics:F1}");
        Debug.Log($"  Technology: {technology:F1}");
        Debug.Log("基本パラメータ:");
        Debug.Log($"  Appearance: {appearance:F1}");
        Debug.Log($"  Toughness: {toughness:F1}");
        Debug.Log($"  Kindness: {kindness:F1}");
        Debug.Log($"  Intelligence: {intelligence:F1}");
        Debug.Log($"  Stress: {stress:F1}");
        Debug.Log($"  Addiction: {addiction:F1}");
    }
    
    /// <summary>
    /// 話題パラメータの合計が100かどうかをチェック
    /// </summary>
    /// <returns>合計が100に近い（誤差0.1以内）かどうか</returns>
    public bool IsTopicParametersValid()
    {
        float total = entertainment + incident + politics + technology;
        return Mathf.Abs(total - 100f) < 0.1f;
    }
    
    #endregion
}