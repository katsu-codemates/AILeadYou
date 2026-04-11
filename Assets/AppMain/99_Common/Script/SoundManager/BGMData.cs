using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "BGMData", menuName = "ScriptableObjects/BGMData")]

public class BGMData : ScriptableObject
{
    // パラメータリスト.
    public List<Parameter> Parameters = new List<Parameter>();


    // ------------------------------------------------------
    // BGMのパラメータ.
    // ------------------------------------------------------
    [System.Serializable]
    public class Parameter
    {
        // 名前.
        public string Name = "";
        // 画像パラメーターのリスト.
        public AudioClip audioClip = null;

    }

    // -----------------------------------------------------------------------
    // bgm名からbgmを取得する.
    // -----------------------------------------------------------------------
    public AudioClip GetBGM(string bgmName)
    {
        foreach (var param in Parameters)
        {
            if (param.Name == bgmName) return param.audioClip;
        }
        return null;
    }
}
