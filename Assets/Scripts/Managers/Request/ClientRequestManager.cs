using Managers;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Net.Sockets;
using System.Threading;
using UnityEngine;
using UnityEngine.Serialization;

public class ClientRequestManager : RequestManager
{
    #region Members
    private ClientNetwork clientNetwork;
    public PlayerType playerType = PlayerType.Undefined;
    
    #region Threads members

    private static readonly Mutex pendingReceiveMutex = new Mutex();
    private bool pendingReceive;

    public override void AddPendingReceive(Socket _socket)
    {
        pendingReceiveMutex.WaitOne();
        pendingReceive = true;
        pendingReceiveMutex.ReleaseMutex();
    }

    private static readonly Mutex pendingSocketMutex = new Mutex();
    private Socket pendingSocket;

    public void AddPendingSocket(Socket _socket)
    {
        pendingSocketMutex.WaitOne();
        pendingSocket = _socket;
        pendingSocketMutex.ReleaseMutex();
    }

    #endregion

    #endregion
    #region MonoBehaviours
    // Start is called before the first frame update
    protected override void Start()
    {
        base.Start();
    }

    // Update is called once per frame
    void Update()
    {

        pendingReceiveMutex.WaitOne();

        if (pendingReceive)
        {
            ReceiveMessage(other);
            pendingReceive = false;
        }

        pendingReceiveMutex.ReleaseMutex();


        pendingSocketMutex.WaitOne();

        if (pendingSocket != null)
        {
            AddClient(pendingSocket);
            pendingSocket = null;
        }

        pendingSocketMutex.ReleaseMutex();
    }

    public override void AddClient(Socket _socket)
    {
        Client newPlayer;

        // if (_game.isStarted)
        /* {
            newPlayer = new Player(PlayerType.Spectator, _socket);
            spectators.Add(newPlayer);
            pendingPlayer.Add(newPlayer);
            return;
        } */

        newPlayer = new Client(PlayerType.Undefined, _socket);
        newPlayer.wrapper = new ReceiveWrapper(this, _socket);
        other = newPlayer;
        
        RequestRole(playerType);
    }
    
    #endregion
    #region Message Handler
    /*
    public override bool ProcessRequestInternal(MessageType _messageType, byte[] data, Client _client)
    {
        bool success = true; // Can be replaced by several returns
        switch (_messageType)
        {
            default:
                break;
        }
        return success;
    }
    */
    
    public override void SendMessage(MessageType _messageType, byte[] _message)
    {
        SendMessage(_messageType, _message, other);
    }
    #endregion
    #region Requests
    #region Handler
    protected override bool HandleWin(byte[] _team)
    {
        bool success = base.HandleWin(_team);
        if (success)
        {
            RequestRole(playerType);
        }
        return success;
    }
    public override bool HandleRoleAttribution(byte[] _data, Client _)
    {
        if (_data.Length != 1)
        {
            Debug.LogWarning("Role attribution: Invalid data length");
        return false;
        }
        StartGameplay();
        PlayerType clientType= (PlayerType)_data[0];
        self.playerType = clientType;
        PlayerType serverType = (PlayerType)(((byte)clientType+1)%2);
        other.playerType = serverType;
        SafeSetTeam(clientType);
        return true;
    }
    #endregion
    #region Sender
    public void RequestRole(PlayerType _pType)
    {
        byte[] data = new byte[1];
        data[0] = (byte)_pType;
        print("Asking for role: " +_pType.ToString());
        SendMessage(MessageType.RoleAttribution, data);
    }
    #endregion
    #endregion
}
