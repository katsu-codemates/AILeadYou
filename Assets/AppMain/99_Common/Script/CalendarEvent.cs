using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// ============================================
// 1. イベント情報クラス（ScenarioIDを含む）
// ============================================
[System.Serializable]
public class CalendarEvent
{
    public string eventName;      // イベント名
    public string scenarioId;     // 再生するシナリオID
    
    public CalendarEvent(string eventName, string scenarioId)
    {
        this.eventName = eventName;
        this.scenarioId = scenarioId;
    }
}

// ============================================
// 2. シーン遷移時にシナリオIDを保持するクラス
// ============================================
public class ScenarioTransitionData : MonoBehaviour
{
    public static ScenarioTransitionData Instance { get; private set; }
    
    private string scenarioIdToPlay = null;
    
    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject);
        }
    }
    
    /// <summary>
    /// 再生するシナリオIDを設定
    /// </summary>
    public void SetScenarioId(string scenarioId)
    {
        scenarioIdToPlay = scenarioId;
        Debug.Log($"シナリオID設定: {scenarioId}");
    }
    
    /// <summary>
    /// シナリオIDを取得して消費（1回のみ取得可能）
    /// </summary>
    public string GetAndConsumeScenarioId()
    {
        string id = scenarioIdToPlay;
        scenarioIdToPlay = null;
        return id;
    }
    
    /// <summary>
    /// シナリオIDが設定されているか確認
    /// </summary>
    public bool HasScenarioId()
    {
        return !string.IsNullOrEmpty(scenarioIdToPlay);
    }
}