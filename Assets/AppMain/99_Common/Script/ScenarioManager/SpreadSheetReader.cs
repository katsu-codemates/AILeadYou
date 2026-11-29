using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Networking;
using Cysharp.Threading.Tasks;
using System.IO;
using System.Linq;

// ・　１つのセルが「" "」で囲まれていて、空白のデータは「""」。
// ・　セル区切りにはコンマ「,」。
// ・　１行をまとめて表示して、次の行に行く時に改行される。
// ・　セル内の改行は通常の改行、セル外の改行は行が進む改行。

public class SpreadSheetReader : MonoBehaviour
{

    // ---------------------------------------------------
    // 仮設置
    string UserName = "山田太郎";

    // シートの列数(Place, Name, Talk, Left, Center, Right, Effect, soundEffect, BGM).
    const int COLUMN_COUNT = 9;
    // ---------------------------------------------------


    void Start()
    {
        // string _sheetId = "1zb0pZYdiJFXPKepiyrqk5_cj9wEiVgVhndIxaR6EpHs";
        // string _sheetName = "TalkData001";
        // LoadSpreadSheet(_sheetId, _sheetName).Forget();
    }

    // ---------------------------------------------------------------------------------
    // スプレッドシートを読み込む.
    // ---------------------------------------------------------------------------------
    public async UniTask<List<StoryData>> LoadSpreadSheet( string id, string name )
    {
        Debug.Log("読み込み開始");
        UnityWebRequest request = UnityWebRequest.Get("https://docs.google.com/spreadsheets/d/" + id + "/gviz/tq?tqx=out:csv&sheet=" + name);
        try
        {
            await request.SendWebRequest();
        }
        catch (UnityWebRequestException e)
        {
            // UniTaskでは通信エラー時にresultを返さず例外になる.
            Debug.LogError($"スプレッドシートの読み込みに失敗しました: sheet={name} / {e.Message}");
            return null;
        }

        if (request.result != UnityWebRequest.Result.Success)
        {
            Debug.LogError($"スプレッドシートの読み込みに失敗しました: sheet={name} / {request.error}");
            return null;
        }

        return GetSheetData( request.downloadHandler.text );
    }

    // ---------------------------------------------------------------------------------
    // スプレッドシートを読み込む.
    // ---------------------------------------------------------------------------------
    List<StoryData> GetSheetData(string text)
    {
        List<string[]> cells = new List<string[]>();
        StringReader reader = new StringReader(text);
        reader.ReadLine();  // 1行目はラベルなので外す
        while (reader.Peek() != -1)
        {
            string line = reader.ReadLine();        // 一行ずつ読み込み
            string result = "";
            while (true)
            {
                int count = 0;
                bool isCell = false;
                foreach (var c in line)
                {
                    // セル内にコンマが使用されている場合にそのコンマを<c>に置き換える.それ以外はそのまま文字列へ.
                    if (c.ToString() == "," && isCell == true) result += "<c>";
                    else result += c.ToString();

                    // 奇数"はセルの開始、偶数は終了.
                    if (c.ToString() == "\"")
                    {
                        count++;
                        isCell = !isCell;
                    }
                }

                // 奇数のまま１行が終わった場合その行のみで完結していないので、一旦resultをリセットしてlineに次の行も読み込む.
                // (" が1つもない行はそのまま1行として扱う. 以前はここで次の行を読み続け、最終行で無限ループになり得た)
                if (count % 2 == 1)
                {
                    string next = reader.ReadLine();
                    // ファイルの終わりに来た場合は、閉じていないセルのまま打ち切る.
                    if (next == null) break;

                    line += "<br>";
                    line += next;

                    result = "";
                }
                else
                {
                    break;
                }
            }

            // Debug.Log(result);

            // 行のセルは,で区切られる。セルごとに分けて配列化.
            string[] elements = result.Split(',');
            cells.Add(elements);
        }

// チェックポイント
        string log = "";
        List<StoryData> storys = new List<StoryData>();
        int rowNumber = 1; // 1行目はラベル.
        foreach( var rawLine in cells )
        {
            rowNumber++;
            var data = new StoryData();

            // 列が足りない行は空のセルで埋める(末尾の空セルが省略されていても読めるように).
            var line = rawLine;
            if( line.Length < COLUMN_COUNT )
            {
                Debug.LogWarning( $"{rowNumber}行目の列数が{line.Length}です({COLUMN_COUNT}列必要)。足りない列は空として読みます。" );
                line = new string[ COLUMN_COUNT ];
                for( int i = 0; i < COLUMN_COUNT; i++ ) line[ i ] = i < rawLine.Length ? rawLine[ i ] : "";
            }
 
            // 最初最後の囲みを消して、コンマ、改行などを元に戻す。
            var trim0 = line[ 0 ].TrimStart( '"' ).TrimEnd( '"' );
            var replace0 = trim0.Replace( "<br>", "\n" );
            replace0 = replace0.Replace( "<c>", "," );
 
            var trim1 = line[ 1 ].TrimStart( '"' ).TrimEnd( '"' );
            var replace1 = trim1.Replace( "<br>" , "\n" );
            replace1 = replace1.Replace( "<c>" , "," );
            replace1 = replace1.Replace("<User>", UserName);
 
            var trim2 = line[ 2 ].TrimStart( '"' ).TrimEnd( '"' );
            var replace2 = trim2.Replace( "<br>" , "\n" );
            replace2 = replace2.Replace( "<c>" , "," );
 
            var trim3 = line[ 3 ].TrimStart( '"' ).TrimEnd( '"' );
            var replace3 = trim3.Replace( "<br>" , "\n" );
            replace3 = replace3.Replace( "<c>" , "," );
 
            var trim4 = line[ 4 ].TrimStart( '"' ).TrimEnd( '"' );
            var replace4 = trim4.Replace( "<br>" , "\n" );
            replace4 = replace4.Replace( "<c>" , "," );
 
            var trim5 = line[ 5 ].TrimStart( '"' ).TrimEnd( '"' );
            var replace5 = trim5.Replace( "<br>" , "\n" );
            replace5 = replace5.Replace( "<c>" , "," );

            var trim6 = line[ 6 ].TrimStart( '"' ).TrimEnd( '"' );
            var replace6 = trim6.Replace( "<br>" , "\n" );
            replace6 = replace6.Replace( "<c>" , "," );

            var trim7 = line[ 7 ].TrimStart( '"' ).TrimEnd( '"' );
            var replace7 = trim7.Replace( "<br>" , "\n" );
            replace7 = replace7.Replace( "<c>" , "," );

            var trim8 = line[ 8 ].TrimStart( '"' ).TrimEnd( '"' );
            var replace8 = trim8.Replace( "<br>" , "\n" );
            replace8 = replace8.Replace( "<c>" , "," );
 
            // データの値を入れる.
            data.Place = replace0;
            data.Name = replace1;
            data.Talk = replace2;
            data.Left = replace3;
            data.Center = replace4;
            data.Right = replace5;
            data.Effect = replace6;
            data.soundEffect = replace7;
            data.BGM = replace8;

            log += $"<場所> {data.Place}, <キャラNo> {data.Name}, <内容> {data.Talk}, <左> {data.Left}, <中> {data.Center}, <右> {data.Right}, <演出> {data.Effect}, <効果音> {data.soundEffect}, <BGM> {data.BGM}\n";
 
            storys.Add( data );
        }
 
        Debug.Log( log );
 
        return storys;
    }
}