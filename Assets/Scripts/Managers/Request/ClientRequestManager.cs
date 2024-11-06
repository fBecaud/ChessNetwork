using System.Collections;
using System.Net.Sockets;
using System.Threading;
using UnityEngine;

public class ClientRequestManager : RequestManager
{
    #region Members
    private ClientNetwork clientNetwork;
    public PlayerType playerType = PlayerType.Undefined;

    private static readonly Mutex sendMutex = new Mutex();

    #region Threads members

    private static readonly Mutex pendingReceiveMutex = new Mutex();
    private bool pendingReceive;

    public override void AddPendingReceive(Socket _socket)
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
            ReceiveMessage(other);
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

        newPlayer = new Client(PlayerType.Undefined, _socket);
        newPlayer.wrapper = new ReceiveWrapper(this, _socket);
        other = newPlayer;
        StartCoroutine(WaitNextFrameAndrequestNicknameCoroutine());
        RequestRole(playerType);
    }
    IEnumerator WaitNextFrameAndrequestNicknameCoroutine()
    {
        yield return new WaitForSeconds(0.5f);
        RequestNicknameAttribution(self.nickName);
    }

    #endregion
    #region Message Handler
    public override void SendMessage(MessageType _messageType, byte[] _message)
    {
        sendMutex.WaitOne();
        SendMessage(_messageType, _message, other);
        sendMutex.ReleaseMutex();
    }
    #endregion
    #region Requests
    #region Handler

    public override bool HandleRoleAttribution(byte[] _data, Client _)
    {
        if (_data.Length != 1)
        {
            Debug.LogWarning("Role attribution: Invalid data length");
            return false;
        }
        StartGameplay();
        PlayerType clientType = (PlayerType)_data[0];
        self.playerType = clientType;
        PlayerType serverType = (PlayerType)(((byte)clientType + 1) % 2);
        other.playerType = serverType;
        SafeSetTeam(clientType);
        return true;
    }
    #endregion
    #region Sender
    public void RequestRole(PlayerType _pType)
    {
        byte[] data = new byte[1];
        data[0] = (byte)_pType;
        print("Asking for role: " + _pType.ToString());
        SendMessage(MessageType.RoleAttribution, data);
    }
    public override void Disconnect()
    {
        Network.Disconnect(other.Socket);
    }

    #endregion
    #endregion
}
