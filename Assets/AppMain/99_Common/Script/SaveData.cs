using System;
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
            Debug.Log(dateTimeString);
            return DateTime.Parse(dateTimeString);
        }     
        set => dateTimeString = value.ToString("yyyy/MM/dd");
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
    public DateTime CurrentDateTime
    {
        get
        {
            var x = new SerializableDateTime(CurrentDateString);
            return x.DateTimeValue;
        }
        set
        {
            CurrentDateString = value.ToString("yyyy/MM/dd");
        }
    }
}