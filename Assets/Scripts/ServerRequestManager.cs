using System.Collections;
using System.Collections.Generic;
using System.Net.Sockets;
using System.Threading;
using UnityEngine;

public class ServerRequestManager : RequestManager
{
    #region Members
    private List<Player> pendingPlayer;

    private Player white;
    private Player black;
    private List<Player> spectators;

    private ServerNetwork serverNetwork = new();

    #region Threads members

    private static readonly Mutex pendingReceivesMutex = new Mutex();
    private readonly List<Player> pendingReceives = new();

    public void AddPendingReceive(Player _player)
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

    void Start()
    {
    }


// Update is called once per frame
void Update()
    {
        
    }
    #endregion
    public void AddPlayer(Socket _socket)
    {
        Player newPlayer;

        // if (_game.isStarted)
        /* {
            newPlayer = new Player(PlayerType.Spectator, _socket);
            spectators.Add(newPlayer);
            pendingPlayer.Add(newPlayer);
            return;
        } */

        newPlayer = new Player(PlayerType.Undefined, _socket);
        pendingPlayer.Add(newPlayer);

        if (pendingPlayer.Count == 2)
            StartGame();
    }
    //Start Game server side
    protected void StartGame()
    {
        int rand = Random.Range(0, 1);

        white = pendingPlayer[rand];
        white.PlayerType = PlayerType.White;

        black = pendingPlayer[rand - 1];
        black.PlayerType = PlayerType.Black;

        pendingPlayer.Clear();

        //Client Output
        //TODO: Send Message to update Team
        //TODO: Send Message to start Game
        base.StartGameplay();
    }
}
