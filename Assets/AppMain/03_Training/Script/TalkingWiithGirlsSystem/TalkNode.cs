using Microsoft.Unity.VisualStudio.Editor;
using UnityEngine;

public class TalkNode
{
    string talkName;
    string talkParam;
    bool isRead;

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
