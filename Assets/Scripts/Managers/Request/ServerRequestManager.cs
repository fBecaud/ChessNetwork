using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Net.Sockets;
using System.Threading;
using TMPro.Examples;
using UnityEngine;
using static ChessGameManager;
using static RequestManager;

public class ServerRequestManager : RequestManager
{
    #region Members
    [SerializeField]
    float timeToRestart = 3f;
    private List<Client> pendingClients = new();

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
    //Returns the nickname of the first corresponding client
    public string GetNameFromTeam(EChessTeam _team)
    {
        PlayerType pType = TeamToType(_team);
        foreach (var client in pendingClients)
        {
            if (client.playerType == pType)
                return client.nickName;
        }
        return "No client found";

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
            || _messageType == MessageType.Surrender
            || _messageType == MessageType.Chat)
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
    /*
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
    */
    public override bool HandleRoleAttribution(byte[] _data, Client _client)
    {
        Console.WriteLine("Role attribution request received");

        if (_data.Length != 1)
        {
            Debug.LogWarning("Role attribution: Invalid data length");
            return false;
        }
        PlayerType requestedType = (PlayerType)_data[0];
        return AttributeRoles(requestedType, _client);
    }
    private bool AttributeRoles(PlayerType _ptype, Client _client)
    {
        PlayerType attributedType = PlayerType.Undefined;

        if (!IsGameStarted &&
                (_ptype == PlayerType.Black
                || _ptype == PlayerType.White))
        {
            attributedType = (PlayerType)UnityEngine.Random.Range(0, 2);
            PlayerType otherTeam = (PlayerType)(((byte)attributedType + 1) % 2);
            self.playerType = otherTeam;
            other = _client;
            other.playerType = attributedType;
            StartGame();
            SafeSetTeam(otherTeam);
        }
        else
            attributedType = PlayerType.Spectator;

        for (int i = 0; i < pendingClients.Count; i++)
            if (pendingClients[i].Socket == _client.Socket)
            {
                pendingClients[i].playerType = attributedType;
                break;
            }
        SendRoleAttribution(attributedType, _client);
        StartCoroutine(WaitForGameStartAndSendPlayPrevious(_client));
        return true;
    }

    override protected bool HandleWin(byte[] _team)
    {
        bool success = base.HandleWin(_team);
        if (success)
        {
            StartCoroutine(WaitForRestart(timeToRestart));
        }
        return success;
    }
    IEnumerator WaitForRestart(float _duration)
    {
        yield return new WaitForSeconds(_duration);
        AttributeRoles(PlayerType.White, other);
    }
    #endregion
    #region Sender
    private IEnumerator WaitForGameStartAndSendPlayPrevious(Client _client)
    {
        // Wait until IsGameStarted is true
        while (!IsGameStarted)
        {
            yield return null; // Wait for the next frame
        }

        // Once IsGameStarted is true, send the previous moves
        SendPlayPrevious(_client);
    }
    public void SendPlayPrevious(Client _client)
    {

        byte[] data = new byte[0];
        foreach (ChessGameManager.Move move in chessGameManager.moves)
            data.Concat(BitConverter.GetBytes((ushort)move.from)).Concat(BitConverter.GetBytes((ushort)move.to));

        if (data.Length < 2)
            return;
        print("Sending move list replay");
        SendMessage(MessageType.PlayPrevious, data, _client);
    }
    public void SendRoleAttribution(PlayerType _role, Client _client)
    {

        byte[] data = new byte[1];
        data[0] = (byte)_role;

        print("Sending role attribution");
        SendMessage(MessageType.RoleAttribution, data, _client);
    }
    #endregion
    #endregion
}
