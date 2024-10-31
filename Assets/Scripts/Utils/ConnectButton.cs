using System.Collections;
using System.Collections.Generic;
using Managers;
using TMPro;
using UnityEngine;

public class ConnectButton : MonoBehaviour
{
    [SerializeField] private TMP_InputField inputField;

    public void ConnectUser()
    {
        ClientNetwork network = (ClientNetwork)SceneSwapper.GetInstance().GetNetwork();
        network.Connect(inputField.text);
    }
}
