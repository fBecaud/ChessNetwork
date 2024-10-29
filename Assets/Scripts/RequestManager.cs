using System;
using System.Collections;
using System.Collections.Generic;
using System.Net.Sockets;
using UnityEngine;

public class NewBehaviourScript : MonoBehaviour
{
    #region Enums

    public enum PlayerRole
    {
        White,
        Black,
        Spectator
    }

    #endregion
    
    #region structs
    
        public struct Player
        {
            public Socket playerSocket;
            public PlayerRole playerRole;
        }
    
    #endregion
    
    // Start is called before the first frame update
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        
    }
}
