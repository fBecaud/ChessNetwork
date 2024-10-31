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

public abstract class RequestManager : MonoBehaviour
{
    #region Members
    public const int SIGNATURE_SIZE = 2;
    public const ushort SIGNATURE = 17593;
    private const int LENGTH_MESSAGE_SIZE = 2;
    private const int TYPE_SIZE = 2;
    protected const int MAX_DATA_SIZE = 512 - SIGNATURE_SIZE - LENGTH_MESSAGE_SIZE - TYPE_SIZE;

    protected bool IsGameStarted = false;

    [SerializeField]
    protected ChessGameManager chessGameManager;
    [SerializeField]
    CameraManager cameraManager;

    private ClientNetwork clientNetwork = new();

    #endregion

    #region Enums
    public enum MessageType : ushort
    {
        Connection,
        RoleAttribution,
        Surrender,
        Play,
        PlayPrevious
    }

    public enum PlayerType : ushort
    {
        White,
        Black,
        Spectator,
        Undefined
    }
    #endregion

    public struct Client
    {
        public Socket Socket;
        public PlayerType PlayerType;
        public string IP;

        public Client(PlayerType _playerType, Socket _socket)
        {
            Socket = _socket;
            PlayerType = _playerType;
            IP = _socket.LocalEndPoint.ToString();
        }
    }
    protected virtual void Start()
    {
        if (!chessGameManager) return;
        
        if (!chessGameManager.requestManager)
            chessGameManager.requestManager = this;
    }
    
    public virtual void AddClient(Socket _socket) { }
    public virtual void AddPendingReceive(Client _player) { }

    public void ReceiveMessage(Client _client)
    {
        MessageType messageType = MessageType.Play;
        byte[] data = ReadMessage(ref messageType, _client);
        ProcessRequest(messageType, data, _client.PlayerType);
    }

    protected virtual byte[] ReadMessage(ref MessageType _messageType, Client _client)
    {
        byte[] messageTypeBytes = new byte[TYPE_SIZE];
        byte[] messageSizeBytes = new byte[LENGTH_MESSAGE_SIZE];

        Network.ReceiveMessage(messageTypeBytes, _client.Socket);
        _messageType = (MessageType)BitConverter.ToUInt16(messageTypeBytes, 0);

        Network.ReceiveMessage(messageSizeBytes, _client.Socket);
        ushort messageSize = BitConverter.ToUInt16(messageSizeBytes, 0);

        byte[] dataBytes = new byte[messageSize];
        Network.ReceiveMessage(dataBytes, _client.Socket);

        return dataBytes;
    }

    abstract public void SendMessage(MessageType _messageType, string _message);

    public void SendMessage(MessageType _messageType, string _message, Client _client)
    {

        byte[] finalPackage = CreateRequest(_messageType, _message);
        Network.SendMessage(finalPackage, _client.Socket);
    }

    protected byte[] CreateRequest(MessageType _messageType, string _message)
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
        return finalPackage;
    }

    public string TeamToString(ChessGameManager.EChessTeam _team)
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
    protected void StartGameplay()
    {
        chessGameManager.PrepareGame(false);
        cameraManager.SetPOV(chessGameManager.GetTeam());
        IsGameStarted = true;
    }
    protected ChessGameManager.EChessTeam TypeToTeam(PlayerType _pType)
    {
        if (_pType == PlayerType.White)
            return ChessGameManager.EChessTeam.White;
        else if (_pType == PlayerType.Black)
            return ChessGameManager.EChessTeam.Black;
        //Default
        return ChessGameManager.EChessTeam.None;
    }
    bool PlayMove(byte[] _move, PlayerType _pType)
    {
        //If spectator asks to play, nothing happens
        if (_pType == PlayerType.Spectator)
            return false;
        ChessGameManager.EChessTeam _team = TypeToTeam(_pType);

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
        chessGameManager.moves.Add(move);
        print("Player " + TeamToString(_team) + " asks or move !" + move.from + move.to);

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
        StartGameplay();
    }
    bool Surrender(byte[] _team)
    {
        ChessGameManager.EChessTeam team = (ChessGameManager.EChessTeam)_team[0];
        //If spectator asks to surrender, nothing happens
        if (team == ChessGameManager.EChessTeam.None)
            return false;
        else if (team == ChessGameManager.EChessTeam.White)
            chessGameManager.EndGame(ChessGameManager.EChessTeam.Black);
        else if (team == ChessGameManager.EChessTeam.Black)
            chessGameManager.EndGame(ChessGameManager.EChessTeam.White);
        print("Player " + TeamToString(team) + " asks for Surrender");
        return true;
    }

    public bool ProcessRequest(MessageType _messageType, byte[] data, PlayerType _pType)
    {
        bool success = true; // Can be replaced by several returns
        switch (_messageType)
        {
            case MessageType.Play:
                success &= PlayMove(data, _pType);
                break;
            case MessageType.Surrender:
                success &= Surrender(data);
                break;
            default:
                break;
        }
        return success;
    }
    public void RequestMove(ChessGameManager.Move _move)
    {
        byte[] data = new byte[2];
        data.Concat(BitConverter.GetBytes((ushort)_move.from));
        print("Asking for move" + _move.from + _move.to);
        SendMessage(MessageType.Play, data.ToString());
    }

    public void RequestSurrender()
    {
        byte[] data = new byte[1];
        data = BitConverter.GetBytes((byte)chessGameManager.GetTeam());
        print("Asking for surrender");
        SendMessage(MessageType.Surrender, data.ToString());
    }

    #endregion




}
