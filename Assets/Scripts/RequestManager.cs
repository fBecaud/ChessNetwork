using System;
using System.Linq;
using System.Net.Sockets;
using System.Text;
using UnityEngine;

public class RequestManager : MonoBehaviour
{
    #region Members
    private const int SIGNATURE_SIZE = 2;
    private const int LENGTH_MESSAGE_SIZE = 2;
    private const int TYPE_SIZE = 2;
    private const int MAX_DATA_SIZE = 512 - SIGNATURE_SIZE - LENGTH_MESSAGE_SIZE - TYPE_SIZE;
    private ushort SIGNATURE = 17593;

    [SerializeField]
    ChessGameManager chessGameManager;
    #endregion

    #region Enums
    public enum MessageType : ushort
    {
        Connection,
        Surrender,
        Play,
    }

    public enum PlayerType : ushort
    {
        White,
        Black,
        Spectator,
    }
    #endregion

    public struct Player
    {
        public Socket Socket;
        public PlayerType PlayerType;
        public string IP;

        Player(PlayerType _playerType, Socket _socket)
        {
            Socket = _socket;
            PlayerType = _playerType;
            IP = _socket.LocalEndPoint.ToString();
        }
    }

    private Player? white;
    private Player? black;
    private System.Collections.Generic.List<Player> spectators;

    private ServerNetwork serverNetwork = new();

    void Start()
    {

    }

    public void AddPlayer(Socket _socket)
    {

    }


    public void ReceiveMessage()
    {

    }

    private string ReadMessage(ref MessageType _messageType)
    {
        byte[] signatureBytes = new byte[SIGNATURE_SIZE];
        byte[] messageTypeBytes = new byte[TYPE_SIZE];
        byte[] messageSizeBytes = new byte[LENGTH_MESSAGE_SIZE];


        serverNetwork.ReceiveMessage(signatureBytes);
        ushort signature = BitConverter.ToUInt16(signatureBytes, 0);

        if (signature != SIGNATURE)
        {
            serverNetwork.Disconnect();
            return "";
        }

        serverNetwork.ReceiveMessage(messageTypeBytes);
        _messageType = (MessageType)BitConverter.ToUInt16(messageTypeBytes, 0);

        serverNetwork.ReceiveMessage(messageSizeBytes);
        ushort messageSize = BitConverter.ToUInt16(messageSizeBytes, 0);

        byte[] dataBytes = new byte[messageSize];
        serverNetwork.ReceiveMessage(dataBytes);
        string message = Encoding.ASCII.GetString(dataBytes, 0, messageSize);

        return message;
    }
    public void SendMessage(MessageType _messageType, string _message)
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

        serverNetwork.SendMessage(finalPackage);
    }


    // Update is called once per frame
    void Update()
    {

    }
    #region Game logic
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
        if (chessGameManager.GetBoardState().IsValidMove(_team, move))
            return false;
        chessGameManager.PlayTurn(move);
        return true;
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
    #endregion


}
