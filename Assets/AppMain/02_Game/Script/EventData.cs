using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// イベント情報を保持するクラス
/// </summary>
[System.Serializable]
public class EventData
{
    /// <summary>
    /// イベント名
    /// </summary>
    public string eventName;
    
    /// <summary>
    /// 再生するシナリオID
    /// </summary>
    public string scenarioId;
    
    /// <summary>
    /// イベント発生月
    /// </summary>
    public int month;
    
    /// <summary>
    /// イベント発生日
    /// </summary>
    public int day;

    public EventData(int month, int day, string eventName, string scenarioId)
    {
        this.month = month;
        this.day = day;
        this.eventName = eventName;
        this.scenarioId = scenarioId;
    }
}