using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class EffectData
{
    public enum EffectType
    {
        None,
        Jump,
        Shake,
    }

    public enum PositionType
    {
        None,
        Left,
        Center,
        Right,
    }

    [System.Serializable]
    public class EffectParam
    {
        public EffectType Effect = EffectType.None;
        public PositionType Position = PositionType.None;
    }

    // エフェクトの設定値
    public const float EFFECT_DURATION = 0.5f;
    public const float JUMP_HEIGHT = 50f;
    public const float SHAKE_DISTANCE = 30f;

    // エフェクトタイプを文字列から取得
    public static EffectType GetEffectType(string effectString)
    {
        switch (effectString)
        {
            case "Jump": return EffectType.Jump;
            case "Shake": return EffectType.Shake;
            default: return EffectType.None;
        }
    }

    // ポジションタイプを文字列から取得
    public static PositionType GetPositionType(string positionString)
    {
        switch (positionString)
        {
            case "Left": return PositionType.Left;
            case "Center": return PositionType.Center;
            case "Right": return PositionType.Right;
            default: return PositionType.None;
        }
    }

    // エフェクト文字列を解析してパラメータを取得
    public static EffectParam ParseEffectString(string effectString)
    {
        EffectParam param = new EffectParam();
        
        if (string.IsNullOrEmpty(effectString))
        {
            return param;
        }

        string[] parts = effectString.Split('|');
        if (parts.Length >= 2)
        {
            param.Effect = GetEffectType(parts[0]);
            param.Position = GetPositionType(parts[1]);
        }

        return param;
    }
}