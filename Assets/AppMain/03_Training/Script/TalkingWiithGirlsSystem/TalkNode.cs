using Microsoft.Unity.VisualStudio.Editor;
using UnityEngine;

public class TalkNode
{
    string talkName;
    string talkParam;
    bool isRead;

    public TalkNode(string name, string param)
    {
        this.talkName = name;
        this.talkParam = param;
    }

    public string GetTalkName()
    {
        return talkName;
    }

    public string GetTalkParam()
    {
        return talkParam;
    }

    public bool IsReadTalk()
    {
        return isRead;
    }

}
