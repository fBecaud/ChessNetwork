using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Sockets;
using System.Threading;
using UnityEngine;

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
    private readonly List<Socket> pendingReceives = new();

    public override void AddPendingReceive(Socket _socket)
    {
        pendingReceivesMutex.WaitOne();
        pendingReceives.Add(_socket);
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

        foreach (var socket in pendingReceives)
        {
            foreach (var client in pendingClients)
            {
                if (client.Socket == socket)
                {
                    ReceiveMessage(client);
                    break;
                }
            }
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
        newPlayer.wrapper = new ReceiveWrapper(this, _socket);
        pendingClients.Add(newPlayer);
    }
    
    //Start Game server side
    protected void StartGame()
    {

        base.StartGameplay();
    }
    #region Message Handler
    public override void SendMessage(MessageType _messageType, byte[] _message)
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
    
    public override bool ProcessRequestInternal(MessageType _messageType, byte[] data, Client _client)
    {
        bool success = true; // Can be replaced by several returns
        switch (_messageType)
        {
            case MessageType.RoleAttribution:
                success &= HandleRoleAttribution(data, _client);
                break;
            
            default:
                break;
        }
        return success;
    }
    
    public bool HandleRoleAttribution(byte[] _data, Client _client)
    {
        if (_data.Length != 2)
        {
            Debug.LogWarning("Role attribution: Invalid data length");
        }
        PlayerType requestedType = (PlayerType)BitConverter.ToUInt16(_data);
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
        return true;
    }
    #endregion
    #region Sender
    public void RequestPlayPrevious(Client _client)
    {

        byte[] data = new byte[0];
        foreach (ChessGameManager.Move move in chessGameManager.moves)
            data.Concat(BitConverter.GetBytes((ushort)move.from));

        print("Asking for move list replay");
        SendMessage(MessageType.PlayPrevious, data, _client);
    }
    public void RequestRoleAttribution(PlayerType _role, Client _client)
    {

        byte[] data = new byte[1];
        data = BitConverter.GetBytes((byte)_role);

        print("Sending role attribution");
        SendMessage(MessageType.RoleAttribution, data, _client);
    }
    #endregion
    #endregion
}
