using System;
using System.Collections.Generic;

namespace AILeadYou.GameData
{
    /// <summary>
    /// セーブファイル(JSON)の形. UnityのJsonUtilityで読み書きするので、公開フィールドだけで作る.
    /// フィールド名を変えると古いセーブデータが読めなくなるので、変えずに足していく.
    /// ゲーム中は GameState を使い、セーブとロードのときだけこの形に変換する.
    /// </summary>
    [Serializable]
    public class SaveData
    {
        /// <summary>セーブデータの形の版. 形を変えて読み替えが必要になったら上げる.</summary>
        public int Version = GameState.SaveVersion;

        // パラメータ. 新しいゲームでは話題パラメータは各25.
        public float Entertainment = 25f;
        public float Incident = 25f;
        public float Politics = 25f;
        public float Technology = 25f;
        public float Appearance;
        public float Toughness;
        public float Kindness;
        public float Intelligence;
        public float Stress;
        public float Addiction;
        // 好感度(この版で追加. 古いセーブデータでは0になる).
        public float NajimiLovePoint;
        public float SumiruLovePoint;
        public float RikkaLovePoint;
        public float ReiLovePoint;

        /// <summary>今日の日付(yyyy/MM/dd).</summary>
        public string CurrentDateString = GameState.FormatDate(GameState.StartDate);
        /// <summary>最後にイベントを発生させた日付(未発生なら空文字).</summary>
        public string HandledEventDateString = "";
        /// <summary>その日の行動(放課後・外出のイベント)を終えた日付(なければ空文字). 育成画面に戻ったら次の日へ進む.</summary>
        public string DayDoneDateString = "";
        /// <summary>予約しているデートの相手(HeroineId の名前. なければ空文字).</summary>
        public string DateHeroine = "";
        /// <summary>予約しているデートの日付(yyyy/MM/dd. なければ空文字).</summary>
        public string DateReservedDateString = "";

        /// <summary>立っているフラグ.</summary>
        public List<string> Flags = new List<string>();
        /// <summary>話題提供で最後に呼んだシナリオ(「相手|話題=シナリオID」. 相手がなければ空).</summary>
        public List<string> LastTopicScenarios = new List<string>();
        /// <summary>終わったシナリオの記録.</summary>
        public List<ScenarioRecord> FinishedScenarios = new List<ScenarioRecord>();
    }

    /// <summary>終わったシナリオの記録.</summary>
    [Serializable]
    public class ScenarioRecord
    {
        public string Id;
        /// <summary>最後まで見た回数.</summary>
        public int Count;
        /// <summary>最後に見終わったゲーム内の日付(yyyy/MM/dd).</summary>
        public string LastDate;
    }
}
