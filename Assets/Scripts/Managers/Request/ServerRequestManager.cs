using System.Collections;
using System.Collections.Generic;
using System.Net.Sockets;
using System.Threading;
using UnityEditor.VersionControl;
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
            AddPlayer(socket);
        }

        pendingSockets.Clear();

        pendingSocketsMutex.ReleaseMutex();
    }
    #endregion
    public void AddPlayer(Socket _socket)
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

        if (pendingClients.Count == 2)
            StartGame();
    }
    //Start Game server side
    protected void StartGame()
    {
        int rand = Random.Range(0, 1);

        white = pendingClients[rand];
        white.PlayerType = PlayerType.White;

        black = pendingClients[rand - 1];
        black.PlayerType = PlayerType.Black;

        pendingClients.Clear();

        //Client Output
        //TODO: Send Message to update Team
        //TODO: Send Message to start Game
        base.StartGameplay();
    }
    #region Message Handler
    public override void SendMessage(MessageType _messageType, string _message)
    {
        foreach(Client client in pendingClients)
        {
            SendMessage(_messageType, _message, client);
        }
    }

    protected override byte[] ReadMessage(ref MessageType _messageType, Client _client)

    {
        byte[] request = base.ReadMessage(ref _messageType, _client);

        //Test request
        //if (request.IsValid())

 
        if (_messageType != MessageType.Connection)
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
}
