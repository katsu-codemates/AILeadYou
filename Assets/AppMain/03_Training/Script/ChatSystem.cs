using System.Collections;
using System.Collections.Generic;
using System.Data.Common;
using UnityEngine;
using UnityEngine.UI;

public class ChatSystem : MonoBehaviour
{
    private int id = 0;
    [SerializeField] InputField chatInputField = null;
    [SerializeField] GameObject chatNodePrefab = null;
    [SerializeField] GameObject content = null;

    // Start is called before the first frame update
    void Start()
    {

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
        Debug.Log($"id: {data.id}, roll: {roll.ToString()}, body: {str}");
    }
}

public enum ChatRoll
{
    MINE,
    OTHERS,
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
