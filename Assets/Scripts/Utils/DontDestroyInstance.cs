using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class DontDestroyInstance : MonoBehaviour
{
    void Awake()
    {
        if(FindObjectOfType<DontDestroyInstance>() != this)
            Destroy(gameObject);
            
        DontDestroyOnLoad(gameObject);
    }

}
