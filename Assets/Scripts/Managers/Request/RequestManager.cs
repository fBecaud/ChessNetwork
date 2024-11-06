using Managers;
using System;
using System.Collections;
using System.Linq;
using System.Net.Sockets;
using System.Text;
using UnityEngine;
using UnityEngine.SceneManagement;
using static ChessGameManager;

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

    #endregion

    #region Enums
    public enum MessageType : ushort
    {
        Connection,
        RoleAttribution,
        NickNameAttribution,
        Surrender,
        Play,
        PlayPrevious,
        Chat,
        Win,
        Disconnection
    }

    public enum PlayerType : byte
    {
        White,
        Black,
        Spectator,
        Undefined
    }
    #endregion

    public class Client
    {
        public Socket Socket;
        public PlayerType playerType;
        public string nickName;
        public ReceiveWrapper wrapper;

        public Client(PlayerType _playerType, Socket _socket)
        {
            Socket = _socket;
            playerType = _playerType;
            wrapper = null;
        }
    }

    public Client self = new(PlayerType.Undefined, null);
    public Client other = new(PlayerType.Undefined, null);
    public event Action<string> SendChat;
    protected virtual void Start()
    {
    }
    protected void SetChessGameManager()
    {
        if (!chessGameManager)
            chessGameManager = FindAnyObjectByType<ChessGameManager>();

        if (!chessGameManager.requestManager)
            chessGameManager.requestManager = this;
    }
    protected void SetCameraGameManager()
    {
        if (!cameraManager)
            cameraManager = FindAnyObjectByType<CameraManager>();
    }
    public virtual void AddClient(Socket _socket) { }
    public virtual void AddPendingReceive(Socket _socket) { }

    public bool HandleChat(byte[] _message)
    {
        string message = Encoding.UTF8.GetString(_message);
        SendChat?.Invoke(message);
        return true;
    }

    public bool HandleNicknameAttribution(byte[] _nickname)
    {
        string nickName = Encoding.UTF8.GetString(_nickname);
        other.nickName = nickName;
        return true;
    }

    public void ReceiveMessage(Client _client)
    {
        MessageType messageType = MessageType.Play;
        byte[] data = ReadMessage(ref messageType, _client);
        if (_client.wrapper != null)
            _client.wrapper.PlayReceive();
        ProcessRequest(messageType, data, _client);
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

    abstract public void SendMessage(MessageType _messageType, byte[] _message);

    public void SendMessage(MessageType _messageType, byte[] _message, Client _client)
    {

        byte[] finalPackage = CreateRequest(_messageType, _message);
        Network.SendMessage(finalPackage, _client.Socket);
    }

    public void RequestChat(string _message, Client _client = null)
    {
        byte[] bytesMessage = Encoding.UTF8.GetBytes(_message);

        if (_client == null)
        {
            SendMessage(MessageType.Chat, bytesMessage);
            return;
        }
        SendMessage(MessageType.Chat, bytesMessage, _client);
    }

    public void RequestNicknameAttribution(string _nickname, Client _client = null)
    {
        byte[] bytesMessage = Encoding.UTF8.GetBytes(_nickname);

        if (_client == null)
        {
            SendMessage(MessageType.NickNameAttribution, bytesMessage);
            return;
        }
        SendMessage(MessageType.NickNameAttribution, bytesMessage, _client);
    }

    protected byte[] CreateRequest(MessageType _messageType, byte[] _message)
    {
        if (_message.Length > MAX_DATA_SIZE)
        {
            Console.WriteLine("error : data to big");
        }

        byte[] signature = BitConverter.GetBytes(SIGNATURE);
        byte[] messageType = BitConverter.GetBytes((ushort)_messageType);
        byte[] messageSize = BitConverter.GetBytes((ushort)_message.Length);
        byte[] finalPackage =
            signature
                .Concat(messageType)
                .Concat(messageSize)
                .Concat(_message)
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
    public abstract bool HandleRoleAttribution(byte[] _data, Client _client);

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
        StartCoroutine(LoadMainSceneAndSetupCoroutine());
    }

    private IEnumerator LoadMainSceneAndSetupCoroutine()
    {
        if (!SceneSwapper.IsAlreadyLoaded("MainScene"))
        {    // Start loading the MainScene asynchronously
            AsyncOperation asyncLoad = SceneManager.LoadSceneAsync("MainScene");

            // Wait until the scene is fully loaded
            while (!asyncLoad.isDone)
            {
                yield return null;
            }
        }
        //safely set up your game
        SetChessGameManager();
        chessGameManager.PrepareGame(false);
        chessGameManager.UpdatePieces();
        IsGameStarted = true;
    }
    protected void SafeSetTeam(PlayerType _team)
    {
        StartCoroutine(WaitStartAndSetTeamCoroutine(_team));
    }

    private IEnumerator WaitStartAndSetTeamCoroutine(PlayerType _team)
    {
        yield return new WaitUntil(() => IsGameStarted); // Waits until StartGame completes

        // Now safe to set the team
        chessGameManager.SetTeam(TypeToTeam(_team));
        SetCameraGameManager();
        cameraManager.SetPOV(chessGameManager.GetTeam());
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
    protected PlayerType TeamToType(ChessGameManager.EChessTeam _team)
    {
        if (_team == ChessGameManager.EChessTeam.White)
            return PlayerType.White;
        else if (_team == ChessGameManager.EChessTeam.Black)
            return PlayerType.Black;
        //Default
        return PlayerType.Undefined;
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
        if (self.playerType != PlayerType.Spectator && !chessGameManager.GetBoardState().IsValidMove(_team, move))
        {
            print("Asking illicit move !");
            return false;
        }
        chessGameManager.PlayTurn(move);
        chessGameManager.moves.Add(move);
        chessGameManager.UpdatePieces();
        print("Player " + TeamToString(_team) + " asks for move " + _move.ToString() + " !");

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
        ChessGameManager.EChessTeam winner;
        //If spectator asks to surrender, nothing happens

        if (team == ChessGameManager.EChessTeam.White)
            winner = ChessGameManager.EChessTeam.Black;
        else if (team == ChessGameManager.EChessTeam.Black)
            winner = ChessGameManager.EChessTeam.White;
        else
            return false;
        byte[] winbyte = new byte[1];
        winbyte[0] = (byte)winner;
        HandleWin(winbyte);
        print("Player " + TeamToString(team) + " asks for Surrender");
        return true;
    }
    virtual protected bool HandleWin(byte[] _team)
    {
        ChessGameManager.EChessTeam team = (ChessGameManager.EChessTeam)_team[0];
        //If spectator asks to win, nothing happens
        if (team == ChessGameManager.EChessTeam.None)
            return false;
        else if (team == TypeToTeam(other.playerType))
            GUIManager.Instance.DisplayWinner(other.nickName);
        else if (team == TypeToTeam(self.playerType))
            GUIManager.Instance.DisplayWinner(self.nickName);
        print("Player " + TeamToString(team) + " has won");
        IsGameStarted = false;
        return true;
    }
    bool HandleDisconnection(Client _client)
    {
        //If spectator asks to win, nothing happens
        if (_client.playerType == PlayerType.White || _client.playerType == PlayerType.Black)
        {
            //Here could be a wait for reconnection
            Network.Disconnect(_client.Socket);
            SceneSwapper.ChangeScene("MainMenu");
            return true;
        }
        else
            return false;
    }

    public bool ProcessRequest(MessageType _messageType, byte[] data, Client _client)
    {
        bool success = true; // Can be replaced by several returns
        switch (_messageType)
        {
            case MessageType.Play:
                success &= PlayMove(data, _client.playerType);
                break;
            case MessageType.Surrender:
                success &= Surrender(data);
                break;
            case MessageType.RoleAttribution:
                success &= HandleRoleAttribution(data, _client);
                break;
            case MessageType.Chat:
                success &= HandleChat(data);
                break;
            case MessageType.Disconnection:
                success &= HandleDisconnection(_client);
                break;
            case MessageType.Win:
                success &= HandleWin(data);
                break;
            case MessageType.NickNameAttribution:
                success &= HandleNicknameAttribution(data);
                break;
            default:
                success &= ProcessRequestInternal(_messageType, data, _client);
                break;
        }
        return success;
    }
    public virtual bool ProcessRequestInternal(MessageType _messageType, byte[] data, Client _client) { return false; }


    public void RequestMove(ChessGameManager.Move _move)
    {
        byte[] data = new byte[2];
        data[0] = (byte)_move.from;
        data[1] = (byte)_move.to;
        print("Asking for move " + _move.ToString() + " !");

        SendMessage(MessageType.Play, data);
    }

    public void RequestSurrender()
    {
        byte[] data = new byte[1];
        data[0] = (byte)chessGameManager.GetTeam();
        print("Asking for surrender");
        SendMessage(MessageType.Surrender, data);
    }
    public void RequestWin(ChessGameManager.EChessTeam _winner)
    {
        byte[] data = new byte[1];
        data[0] = (byte)_winner;
        print("Asking for victory for " + (_winner == EChessTeam.White ? "White" : "Black") + " !");

        SendMessage(MessageType.Win, data);
    }
    public void RequestDisconnection()
    {
        byte[] data = new byte[0];
        print(self.nickName + " has been disconnected !");
        SendMessage(MessageType.Disconnection, data);
        Disconnect();
    }
    public abstract void Disconnect();
    #endregion




}
