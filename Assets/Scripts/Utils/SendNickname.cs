using System.Collections;
using System.Collections.Generic;
using Managers;
using TMPro;
using Unity.Properties;
using UnityEngine;

public class SendNickname : MonoBehaviour
{
    [SerializeField] private TMP_InputField inputField;
    
    public void enterNickname()
    {
        if (inputField.text.Length == 0) return;
        
        SceneSwapper.GetInstance().Nickname = inputField.text;
        SceneSwapper.ChangeScene("MainMenu");
    }
}
