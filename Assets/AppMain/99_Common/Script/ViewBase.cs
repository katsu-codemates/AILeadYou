using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using System.IO;

public class ViewBase : MonoBehaviour
{

    // ビューのトランジション.
    UITransition transition = null;
    // ビューのトランジション.
    public UITransition Transition 
    {
        get 
        {
            if( transition == null ) transition = GetComponent<UITransition>();
            return transition;
        }
    }

    // // ビューのサウンドトランジション.
    // SoundTransition soundTransition = null;
    // // ビューのサウンドトランジション.
    // public SoundTransition SoundTransition 
    // {
    //     get 
    //     {
    //         if( soundTransition == null ) soundTransition = GetComponent<SoundTransition>();
    //         return soundTransition;
    //     }
    // }

    // シーンベースクラス.
    public SceneBase Scene = null;
    
    // --------------------------------------------------------------------
    /// <summary>
    /// フォルダとファイルの存在チェック.
    /// </summary>
    // --------------------------------------------------------------------
    public void Check( string folderPath, string filePath )
    {
        if( Directory.Exists( folderPath ) == true )
        {
        }
        else
        {
            //ディレクトリ作成
            Directory.CreateDirectory( folderPath );
            Debug.Log( "Create Savedata Folder..." );
        }
        CheckFile( filePath );
    }
    //--------------------------------------------------------------------
    /// <summary>
    /// ファイルの存在チェックをしてなければ新規作成する.
    /// </summary>
    //--------------------------------------------------------------------
    void CheckFile( string filePath )
    {
        //指定したパスのファイルがないか
        if ( File.Exists( filePath ) == true )
        {
            // あるのでOK.
            return;
        }
        else
        {
            // ないので新規に作成.
            var savedata = new SaveData();
            var json = JsonUtility.ToJson( savedata );
            Debug.Log( "Create New Save Data..." );
            
            // 書き込み
            bool isAppend = false; // 上書き or 追記
            using (var fw = new StreamWriter( filePath, isAppend, System.Text.Encoding.GetEncoding("UTF-8") ))
            {
                fw.Write( json );
            }
        } 
    }
    //--------------------------------------------------------------------
    /// <summary>
    /// セーブ.
    /// <summary>
    //--------------------------------------------------------------------
    public void Save( SaveData data )
    {
        var json = JsonUtility.ToJson( data );
        Debug.Log( "SaveData \n" + json );
        
        // 書き込み
        string folderPath = Application.persistentDataPath + "/savedata";
        string filePath = folderPath  + "/savedata.json";
        Check( folderPath, filePath );
 
        bool isAppend = false; // 上書き or 追記
        using (var fs = new StreamWriter( filePath, isAppend, System.Text.Encoding.GetEncoding("UTF-8") ))
        {
            fs.Write( json );
        }
    }
    // --------------------------------------------------------------------
    /// <summary>
    /// ロード.
    /// </summary>
    // --------------------------------------------------------------------
    public SaveData Load()
    {
        string folderPath = Application.persistentDataPath + "/savedata";
        string filePath = folderPath + "/savedata.json";
        Check( folderPath, filePath );
 
        // 一気に読み込む
        using (var sr = new StreamReader( filePath, System.Text.Encoding.GetEncoding("UTF-8") ))
        {
            string result = sr.ReadToEnd();
            Debug.Log(result);
            return JsonUtility.FromJson<SaveData>( result );
        }
    }

    // -------------------------------------------------------
    // ビューオープン時コール.
    // -------------------------------------------------------
    public virtual void OnViewOpened()
    {
        Debug.Log("View Open");
    }

    // -------------------------------------------------------
    // ビュークローズ時コール.
    // -------------------------------------------------------
    public virtual void OnViewClosed()
    {
        Debug.Log( "View Close" );
    }
}