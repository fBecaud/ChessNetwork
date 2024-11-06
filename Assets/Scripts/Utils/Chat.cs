using System;
using System.Collections;
using System.Collections.Generic;
using Managers;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class Chat : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI textMesh;
    [SerializeField] private TMP_InputField inputField;

    private RequestManager requestManager;
    
    // Start is called before the first frame update
    void Awake()
    {
        requestManager = SceneSwapper.GetInstance().GetRequestManager();
    }

    private void OnEnable()
    {
        requestManager.SendChat += AddMessage;
    }

    private void OnDisable()
    {
        requestManager.SendChat -= AddMessage;
    }

    public void AddMessage(string _message, RequestManager.Client _client)
    {
        AddMessage(_message, _client.nickName);
    }

    public void AddMessage(string _message, string _nickname)
    {
        textMesh.text += "\n" + _nickname + " : " + _message;
    }
    
    public void AddMessage(string _message)
    {
        textMesh.text += "\n" + _message;
    }

    // Update is called once per frame
    void Update()
    {
        if (Input.GetKey(KeyCode.Return))
        {
            if(inputField.text.Length == 0)
                return;
            
            AddMessage(inputField.text, "You");
            requestManager.RequestChat(requestManager.self.nickName + " : " + inputField.text);
            inputField.text = "";
        }
    }
}
