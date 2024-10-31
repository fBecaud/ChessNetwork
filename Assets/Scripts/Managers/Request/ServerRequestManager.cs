using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Threading;
using UnityEditor.VersionControl;
using UnityEngine;
using UnityEngine.Scripting.APIUpdating;
using static ChessGameManager;
using static RequestManager;

public class ServerRequestManager : RequestManager
{
    #region Members
    private List<Client> pendingClients = new();

    private Client white;
    private Client black;
    private List<Client> spectators = new();

    private ServerNetwork serverNetwork = new();

    #region Threads members

    private static readonly Mutex pendingReceivesMutex = new Mutex();
    private readonly List<Client> pendingReceives = new();

    public override void AddPendingReceive(Client _player)
    {
        pendingReceivesMutex.WaitOne();
        pendingReceives.Add(_player);
        pendingReceivesMutex.ReleaseMutex();
    }

    private static readonly Mutex pendingSocketsMutex = new Mutex();
    private readonly List<Socket> pendingSockets = new();

    public void AddPendingSocket(Socket _socket)
    {
        pendingSocketsMutex.WaitOne();
        pendingSockets.Add(_socket);
        pendingSocketsMutex.ReleaseMutex();
    }
    
    private List<ReceiveWrapper> clientsWrapper = new();

    #endregion

    #endregion

    #region Monobehaviours

    protected override void Start()
    {
        base.Start();
    }


    // Update is called once per frame
    void Update()
    {

        pendingReceivesMutex.WaitOne();

        foreach (var player in pendingReceives)
        {
            ReceiveMessage(player);
        }

        pendingReceives.Clear();

        pendingReceivesMutex.ReleaseMutex();


        pendingSocketsMutex.WaitOne();

        foreach (var socket in pendingSockets)
        {
            AddClient(socket);
        }

        pendingSockets.Clear();

        pendingSocketsMutex.ReleaseMutex();
    }
    #endregion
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
        pendingClients.Add(newPlayer);
        clientsWrapper.Add(new ReceiveWrapper(this, newPlayer));
        
    }
    //Start Game server side
    protected void StartGame()
    {

        base.StartGameplay();
    }
    #region Message Handler
    public override void SendMessage(MessageType _messageType, string _message)
    {
        foreach (Client client in pendingClients)
        {
            SendMessage(_messageType, _message, client);
        }
    }

    protected override byte[] ReadMessage(ref MessageType _messageType, Client _client)

    {
        byte[] request = base.ReadMessage(ref _messageType, _client);

        //Test request
        //if (request.IsValid())


        if (_messageType == MessageType.Play
            || _messageType == MessageType.Surrender)
            SendToAllBut(request, _client);
        return request;
    }

    private void SendToAllBut(byte[] _request, Client _client)
    {
        foreach (Client client in pendingClients)
        {
            if (client.Socket == _client.Socket)
                break;
            Network.SendMessage(_request, client.Socket);
        }
    }
    #endregion

    #region Requests
    #region Handler
    public void HandleRoleAttribution(byte[] _data, Client _client)
    {
        if (_data.Length != 1)
        {
            Debug.LogWarning("Role attribution: Invalid data length");
        }
        PlayerType requestedType = (PlayerType)_data[0];
        PlayerType attributedType = PlayerType.Undefined;

        if (!IsGameStarted &&
                (requestedType == PlayerType.Black
                || requestedType == PlayerType.White))
        {
            attributedType = (PlayerType)UnityEngine.Random.Range(0, 1);
            PlayerType otherTeam = (PlayerType)(((byte)attributedType + 1) % 2);
            chessGameManager.SetTeam(TypeToTeam(otherTeam));
            StartGame();
        }
        else
            attributedType = PlayerType.Spectator;

        RequestRoleAttribution(attributedType, _client);
        RequestPlayPrevious(_client);
    }
    #endregion
    #region Sender
    public void RequestPlayPrevious(Client _client)
    {

        byte[] data = new byte[0];
        foreach (ChessGameManager.Move move in chessGameManager.moves)
            data.Concat(BitConverter.GetBytes((ushort)move.from));

        print("Asking for move list replay");
        SendMessage(MessageType.PlayPrevious, data.ToString(), _client);
    }
    public void RequestRoleAttribution(PlayerType _role, Client _client)
    {

        byte[] data = new byte[1];
        data = BitConverter.GetBytes((byte)_role);

        print("Sending role attribution");
        SendMessage(MessageType.RoleAttribution, data.ToString(), _client);
    }
    #endregion
    #endregion
}
