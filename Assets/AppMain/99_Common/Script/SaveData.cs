using System;
using System.Globalization;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class SerializableDateTime
{
    private string dateTimeString;

    public SerializableDateTime(string dateTimeString)
    {
        this.dateTimeString = dateTimeString;
    }

    public DateTime DateTimeValue
    {
        get
        {
            // 端末の地域設定に左右されないよう、書式とカルチャを固定して読む.
            return DateTime.ParseExact(dateTimeString, "yyyy/MM/dd", CultureInfo.InvariantCulture);
        }     
        set => dateTimeString = value.ToString("yyyy/MM/dd", CultureInfo.InvariantCulture);
    }
}

public class SaveData
{
    public float Entertainment;
    public float Incident;
    public float Politics;
    public float Technology;
    public float Appearance;
    public float Toughness;
    public float Kindness;
    public float Intelligence;
    public float Stress;
    public float Addiction;
    public string CurrentDateString = "2025/04/05";
    // 最後にイベントを発生させた日付(未発生なら空文字).
    public string HandledEventDateString = "";
    public DateTime CurrentDateTime
    {
        get
        {
            var x = new SerializableDateTime(CurrentDateString);
            return x.DateTimeValue;
        }
        set
        {
            CurrentDateString = value.ToString("yyyy/MM/dd", CultureInfo.InvariantCulture);
        }
    }

    public DateTime? HandledEventDateTime
    {
        get
        {
            if (string.IsNullOrEmpty(HandledEventDateString)) return null;
            return new SerializableDateTime(HandledEventDateString).DateTimeValue;
        }
        set
        {
            HandledEventDateString = value.HasValue ? value.Value.ToString("yyyy/MM/dd", CultureInfo.InvariantCulture) : "";
        }
    }
}