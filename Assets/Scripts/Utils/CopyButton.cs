using System.Collections;
using System.Collections.Generic;
using System.Net;
using TMPro;
using UnityEngine;
using UnityEngine.UIElements;

public class CopyButton : MonoBehaviour
{
    [SerializeField] private TMP_InputField inputField;
    // Start is called before the first frame update
    void Start()
    {
        string host = Dns.GetHostName();
        IPHostEntry ip = Dns.GetHostEntry(host); 
        inputField.text = Network.Get1stIPv4(ip).ToString();
    }

    public void CopyText()
    {
        GUIUtility.systemCopyBuffer = inputField.text;
    }
}
