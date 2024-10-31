using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Scripting.APIUpdating;
using static RequestManager;
using Random = UnityEngine.Random;

public class RequestManager : MonoBehaviour
{
    #region Members
    public const int SIGNATURE_SIZE = 2;
    public const ushort SIGNATURE = 17593;
    private const int LENGTH_MESSAGE_SIZE = 2;
    private const int TYPE_SIZE = 2;
    private const int MAX_DATA_SIZE = 512 - SIGNATURE_SIZE - LENGTH_MESSAGE_SIZE - TYPE_SIZE;

    [SerializeField]
    ChessGameManager chessGameManager;
    [SerializeField]
    CameraManager cameraManager;
    #endregion

    #region Enums
    public enum MessageType : ushort
    {
        Connection,
        Surrender,
        Play
    }

    public enum PlayerType : ushort
    {
        White,
        Black,
        Spectator,
        Undefined
    }
    #endregion

    public struct Player
    {
        public Socket Socket;
        public PlayerType PlayerType;
        public string IP;

        public Player(PlayerType _playerType, Socket _socket)
        {
            Socket = _socket;
            PlayerType = _playerType;
            IP = _socket.LocalEndPoint.ToString();
        }
    }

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

    private List<Player> pendingPlayer;

    private Player white;
    private Player black;
    private List<Player> spectators;

    private ServerNetwork serverNetwork;

    void Start()
    {
        serverNetwork = new ServerNetwork(this);
    }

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

    public void ReceiveMessage(Player _player)
    {
        MessageType messageType = MessageType.Play;
        ReadMessage(ref messageType, _player);
    }

    private byte[] ReadMessage(ref MessageType _messageType, Player _player)
    {
        byte[] messageTypeBytes = new byte[TYPE_SIZE];
        byte[] messageSizeBytes = new byte[LENGTH_MESSAGE_SIZE];

        Network.ReceiveMessage(messageTypeBytes, _player.Socket);
        _messageType = (MessageType)BitConverter.ToUInt16(messageTypeBytes, 0);

        Network.ReceiveMessage(messageSizeBytes, _player.Socket);
        ushort messageSize = BitConverter.ToUInt16(messageSizeBytes, 0);

        byte[] dataBytes = new byte[messageSize];
        Network.ReceiveMessage(dataBytes, _player.Socket);

        return dataBytes;
    }

    public void SendMessage(MessageType _messageType, string _message, Player _player)
    {
        if (_message.Length > MAX_DATA_SIZE)
        {
            Console.WriteLine("error : data to big");
        }

        byte[] signature = BitConverter.GetBytes(SIGNATURE);
        byte[] messageType = BitConverter.GetBytes((ushort)_messageType);
        byte[] data = Encoding.ASCII.GetBytes(_message);
        byte[] messageSize = BitConverter.GetBytes((ushort)data.Length);
        byte[] finalPackage =
            signature
                .Concat(messageType)
                .Concat(messageSize)
                .Concat(data)
                .ToArray();

        Network.SendMessage(finalPackage, _player.Socket);
    }
    //Start Game server side
    private void StartGame()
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
        StartGameplay();
    }

    protected string TeamToString(ChessGameManager.EChessTeam _team)
    {
        if (_team == ChessGameManager.EChessTeam.White)
            return "White";
        else if (_team == ChessGameManager.EChessTeam.Black)
            return "Black";
        return "None";
    }
    //Set Team client side
    private void SetTeam(PlayerType _pType)
    {
        ChessGameManager.EChessTeam team = ChessGameManager.EChessTeam.None;

        if (_pType == PlayerType.White)
            team = ChessGameManager.EChessTeam.White;
        else if (_pType == PlayerType.Black)
            team = ChessGameManager.EChessTeam.Black;
        chessGameManager.SetTeam(team);


        print("Team set to " + TeamToString(team));
    }

    #region Game logic
    //Start Game client side
    void StartGameplay()
    {

        chessGameManager.PrepareGame(false);
        cameraManager.SetPOV(chessGameManager.GetTeam());
    }
    bool PlayMove(byte[] _move, PlayerType _pType)
    {
        ChessGameManager.EChessTeam _team = ChessGameManager.EChessTeam.None;
        //If spectator asks to play, nothing happens
        if (_pType == PlayerType.Spectator)
            return false;
        else if (_pType == PlayerType.White)
            _team = ChessGameManager.EChessTeam.White;
        else if (_pType == PlayerType.Black)
            _team = ChessGameManager.EChessTeam.Black;


        ChessGameManager.Move move;
        move.from = _move[0];
        move.to = _move[1];
        //Test Licicity of a move
        if (!chessGameManager.GetBoardState().IsValidMove(_team, move))
        {
            print("Asking illicit move !");
            return false; 
        }
        chessGameManager.PlayTurn(move);
        print("Player "+ TeamToString(_team) +" asks or move !" + move.from + move.to);

        return true;
    }
    void PlayPreviousMoves(byte[] _moves, PlayerType _pType)
    {
        for (int i = 0; i < _moves.Length; i += 2)
        {

            ChessGameManager.Move move;
            move.from = _moves[i];
            move.to = _moves[i + 1];
            chessGameManager.PlayTurn(move);
        }
    }
    bool Surrender(PlayerType _pType)
    {
        ChessGameManager.EChessTeam _team = ChessGameManager.EChessTeam.None;
        //If spectator asks to play, nothing happens
        if (_pType == PlayerType.Spectator)
            return false;
        else if (_pType == PlayerType.White)
            chessGameManager.EndGame(ChessGameManager.EChessTeam.Black);
        else if (_pType == PlayerType.Black)
            chessGameManager.EndGame(ChessGameManager.EChessTeam.White);
        print("Player " + _team + " asks for Surrender");
        return true;
    }

    public bool ProcessRequest(MessageType _messageType, byte[] data, PlayerType _pType)
    {
        bool success = false; // Can be replaced by several
        switch (_messageType)
        {
            case MessageType.Play:
                success = PlayMove(data, _pType);
                break;
            case MessageType.Surrender:
                success = Surrender(_pType);
                break;
            default:
                break;
        }
        return success;
    }
    public void RequestMove(ChessGameManager.Move _move)
    {
        byte[] data = new byte[2];
        data = BitConverter.GetBytes((ushort)_move.from);
        print("Asking for move" + _move.from + _move.to);
        //SendMessage(MessageType.Play, data, player);
    }

    public void RequestSurrender(ChessGameManager.Move _move)
    {
        byte[] data = new byte[0];
        data = BitConverter.GetBytes((ushort)_move.from);
        print("Asking for surrender");
        //SendMessage(MessageType.Surrender, data, player);
    }

    #endregion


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

}
