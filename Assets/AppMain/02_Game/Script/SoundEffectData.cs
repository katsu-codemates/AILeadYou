using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "SoundEffectData", menuName = "ScriptableObjects/SoundEffectData")]

public class SoundEffectData : ScriptableObject
{
    public List<Parameter> Parameters = new List<Parameter>();

    [System.Serializable]
    public class Parameter
    {
        // 名前.
        public string Name = "";
        //効果音ファイルのリスト.
        public AudioClip AudioClip = null;
    }

    public AudioClip GetAudioClip(string name)
    {
        foreach( var param in Parameters )
        {
            if( param.Name == name ) return param.AudioClip;
        }
        return null;
    }
}
