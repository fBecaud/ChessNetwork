using System;
using System.Collections;
using System.Collections.Generic;
using System.Net.Sockets;
using System.Threading;
using UnityEngine;

public class ClientRequestManager : RequestManager
{
    #region Members
    private Client server;
    private ClientNetwork clientNetwork;

    #region Threads members

    private static readonly Mutex pendingReceiveMutex = new Mutex();
    private bool pendingReceive;

    public override void AddPendingReceive(Client _client)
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

    private ReceiveWrapper serverWrapper;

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
            ReceiveMessage(server);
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
        server = newPlayer;
        serverWrapper = new ReceiveWrapper(this, newPlayer);

    }
    #endregion
    #region Message Handler
    public override void SendMessage(MessageType _messageType, string _message)
    {
        SendMessage(_messageType, _message, server);
    }
    #endregion
    #region Requests
    #region Handler
    public void HandleRoleAttribution(byte[] _data)
    {
        if (_data.Length != 1)
            Debug.LogWarning("Role attribution: Invalid data length");
        chessGameManager.SetTeam(TypeToTeam((PlayerType)_data[0])); //Nice conversion bro °o^
    }
    #endregion
    #region Sender
    public void RequestRole(PlayerType _pType)
    {
        byte[] data = new byte[1];
        data = BitConverter.GetBytes((byte)_pType);
        print("Asking for role: " +_pType.ToString());
        SendMessage(MessageType.RoleAttribution, data.ToString());
    }
    #endregion
    #endregion
}
