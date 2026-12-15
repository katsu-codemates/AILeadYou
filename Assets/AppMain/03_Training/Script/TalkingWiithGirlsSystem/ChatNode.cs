using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class ChatNode : MonoBehaviour
{
    private ChatData chatData;

    [SerializeField] LayoutGroup layoutGroup = null;
    [SerializeField] Image chatBoard = null;
    [SerializeField] Text chatText = null;
    [SerializeField] Image chatIcon = null;
    [SerializeField] Sprite mineSprite = null;
    [SerializeField] Sprite otherSprite = null;


    public void Init(ChatData data)
    {
        chatData = data;
        chatText.text = chatData.body;

        if (chatData.roll == ChatRoll.MINE)
        {
            chatIcon.sprite = mineSprite;
            layoutGroup.childAlignment = TextAnchor.MiddleRight;
            chatBoard.color = new Color(0f, 1f, 1f);
            chatIcon.transform.SetSiblingIndex(1);
        }

        if (chatData.roll == ChatRoll.OTHERS)
        {
            chatIcon.sprite = otherSprite;
            layoutGroup.childAlignment = TextAnchor.MiddleLeft;
            chatBoard.color = new Color(1f, 1f, 1f);
            chatIcon.transform.SetSiblingIndex(0);
        }

        if (chatData.roll == ChatRoll.SYSTEM)
        {
            chatIcon.gameObject.SetActive(false);
            layoutGroup.childAlignment = TextAnchor.MiddleCenter;
            chatBoard.color = new Color(0.85f, 0.85f, 0.85f);
        }
    }

    // Start is called before the first frame update
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        
    }
}
