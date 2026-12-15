using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class ChatSystem : MonoBehaviour
{
    private int id = 0;
    [SerializeField] InputField chatInputField = null;
    [SerializeField] GameObject chatNodePrefab = null;
    [SerializeField] GameObject content = null;
    // 相手の名前を出すテキスト(未設定なら子の「Title」から探す).
    [SerializeField] TMP_Text titleText = null;
    // 手入力欄(デバッグ用. 未設定なら子の「ChatArea/Input」を探す). 会話を見せるときは隠す.
    [SerializeField] GameObject inputArea = null;
    // 新しい吹き出しが見えるように下へスクロールする(未設定なら子から探す).
    [SerializeField] ScrollRect scrollRect = null;

    void Awake()
    {
        if (titleText == null)
        {
            var title = transform.Find("Title");
            if (title != null) titleText = title.GetComponentInChildren<TMP_Text>(true);
        }
        if (inputArea == null)
        {
            var input = transform.Find("ChatArea/Input");
            if (input != null) inputArea = input.gameObject;
        }
        if (scrollRect == null) scrollRect = GetComponentInChildren<ScrollRect>(true);
    }

    // -----------------------------------------------------------------
    // 会話を見せる用意をする: 吹き出しを消し、タイトルを相手の名前にし、手入力欄を隠す.
    // -----------------------------------------------------------------
    public void Begin(string title)
    {
        Clear();
        if (titleText != null) titleText.text = title;
        if (inputArea != null) inputArea.SetActive(false);
    }

    // -----------------------------------------------------------------
    // 吹き出しをすべて消す.
    // -----------------------------------------------------------------
    public void Clear()
    {
        if (content == null) return;
        for (int i = content.transform.childCount - 1; i >= 0; i--)
        {
            Destroy(content.transform.GetChild(i).gameObject);
        }
    }

    // -----------------------------------------------------------------
    // 吹き出しを1つ足す(デートの誘いと返事など、プログラムから出す文).
    // -----------------------------------------------------------------
    public void AddMessage(ChatRoll roll, string body)
    {
        id++;
        var data = new ChatData(id, roll, body);
        GameObject chatNode = Instantiate<GameObject>(chatNodePrefab, content.transform, false);
        chatNode.GetComponent<ChatNode>().Init(data);
        ScrollToBottom();
    }

    void ScrollToBottom()
    {
        if (scrollRect == null) return;
        Canvas.ForceUpdateCanvases();
        scrollRect.verticalNormalizedPosition = 0f;
    }

    public void OnClickMineButton()
    {
        CreateChatNode(ChatRoll.MINE);
    }

    public void OnClickOthersButton()
    {
        CreateChatNode(ChatRoll.OTHERS);
    }

    private void CreateChatNode(ChatRoll roll)
    {
        id++;
        string str = chatInputField.text;
        chatInputField.text = "";
        ChatData data = new ChatData(id, roll, str);
        GameObject chatNode = Instantiate<GameObject>(chatNodePrefab, content.transform, false);
        chatNode.GetComponent<ChatNode>().Init(data);
        ScrollToBottom();
        Debug.Log($"id: {data.id}, roll: {roll.ToString()}, body: {str}");
    }
}

public enum ChatRoll
{
    MINE,
    OTHERS,
    // 結果などのお知らせ(中央に、アイコンなしで出す).
    SYSTEM,
}

public class ChatData
{
    public int id;
    public ChatRoll roll;
    public string body;

    public ChatData(int id, ChatRoll roll, string body)
    {
        this.id = id;
        this.roll = roll;
        this.body = body;
    }
}
