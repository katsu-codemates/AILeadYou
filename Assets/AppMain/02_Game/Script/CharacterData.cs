using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using static CharacterData;

[CreateAssetMenu(fileName = "CharacterData", menuName = "ScriptableObjects/CharacterData")]
public class CharacterData : ScriptableObject
{
    // ------------------------------------------------------
    // キャラクター定義.
    // ------------------------------------------------------
    public enum Type
    {
        None = 0,
        Girl = 1,
        Orekun = 2,
        AI = 3
    }

    // ------------------------------------------------------
    // 画像のための表情定義.
    // ------------------------------------------------------
    public enum EmotionType
    {
        None,
        Smile,
        Crying,
        Angry,
    }

    // ------------------------------------------------------
    // 画像と表情の関連付けパラメータ.
    // ------------------------------------------------------
    [System.Serializable]
    public class ImageParam
    {
        // 表情タイプ.
        public EmotionType Emotion = EmotionType.None;
        // 画像.
        public Sprite Sprite = null;
    }

    // ------------------------------------------------------
    // キャラのパラメータ.
    // ------------------------------------------------------
    [System.Serializable]
    public class Parameter
    {
        // 名前.
        public string DisplayName = "";
        // キャラタイプ.
        public Type Character = Type.None;
        // 画像パラメーターのリスト.
        public List<ImageParam> ImageParams = new List<ImageParam>();

        // -----------------------------------------------------------------------
        // 表情タイプから画像を取得する.
        // -----------------------------------------------------------------------
        public Sprite GetEmotionSprite( EmotionType emotion )
        {
            foreach( var img in ImageParams )
            {
                if( img.Emotion == emotion ) return img.Sprite;
            }
            return null;
        }
    }

    // パラメータリスト.
    public List<Parameter> Parameters = new List<Parameter>();

    // -----------------------------------------------------------------------
    // キャラ番号から表示名を取得.
    // -----------------------------------------------------------------------
    public string GetCharacterName(string characterNumber)
    {
        if (characterNumber == "0" || characterNumber == "") return "";
        else
        {
            var param = GetParameterFromNumber(characterNumber);
            if (param == null)
            {
                Debug.LogError($"キャラ番号 {characterNumber} がCharacterDataに登録されていません。");
                return "";
            }
            return param.DisplayName;
        }
    }

    // -----------------------------------------------------------------------
    // キャラ番号からパラメータを取得.
    // -----------------------------------------------------------------------
    Parameter GetParameterFromNumber(string characterNumber)
    {
        foreach (var param in Parameters)
        {
            var typeInt = (int)param.Character;
            var typeStr = typeInt.ToString();

            if (typeStr == characterNumber) return param;
        }
        return null;
    }
    
    // -----------------------------------------------------------------------
    // 文字列のデータからキャラ画像を取得する.
    // -----------------------------------------------------------------------
    public Sprite GetCharacterSprite( string dataString )
    {
        if( string.IsNullOrEmpty( dataString ) ) return null;

        string[] numAndEmo = dataString.Split('|');
        // キャラ番号.
        string num = numAndEmo[0];
        // 表情(「番号|表情」の形でない場合は表情なし扱い).
        string emo = numAndEmo.Length >= 2 ? numAndEmo[1] : "";
 
        if( num != "0" && num != "1" && num != "2" && num != "3" )
        {
            Debug.Log( "入力データが正しくありません。" + dataString );
            return null;
        }
 
        Parameter param = GetParameterFromNumber( num );
        if( param == null )
        {
            Debug.LogError( $"キャラ番号 {num} がCharacterDataに登録されていません。" + dataString );
            return null;
        }
        EmotionType emotion = GetEmotionType( emo );
        Sprite sprite = param.GetEmotionSprite( emotion );
 
        return sprite;
    }
 
    // -----------------------------------------------------------------------
    // 表情部分の文字列からEmotationTypeを取得する。
    // -----------------------------------------------------------------------
    EmotionType GetEmotionType( string emotionString )
    {
        switch( emotionString )
        {
            case "Smile": return EmotionType.Smile;
            case "Crying": return EmotionType.Crying;
            case "Angry": return EmotionType.Angry;
            default: return EmotionType.None;
        }
    }
}