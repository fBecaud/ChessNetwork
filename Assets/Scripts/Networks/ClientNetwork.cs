
using Managers;
using System;
using System.Net;
using System.Net.Sockets;
using System.Threading;
using UnityEngine;

public class ClientNetwork : Network
{
    [SerializeField] private ClientRequestManager requestManager;
    private Thread connectThread;
    public SceneSwapper.GameType type;
    public ClientNetwork()
    {
    }

    private void Start()
    {
        Connect("localhost");
    }

     public void Connect(string IP)
    {
        // Getting ip address using host name 
        IPHostEntry ip = Dns.GetHostEntry(IP);
        //IPHostEntry ip = Dns.GetHostEntry("localhost");
        //IPAddress chosenIP = ip.AddressList[1];
        
        IPAddress chosenIP = Get1stIPv4(ip);
        Console.WriteLine(chosenIP.ToString()); 
            
        serverEP = new IPEndPoint(chosenIP, port);
        socket = new Socket(chosenIP.AddressFamily, SocketType.Stream, ProtocolType.Tcp);

        connectThread = new Thread(ThreadBody);
        connectThread.Start();
    }
    
    private void ThreadBody()
    {
        StartConnection();
    }

    private void StartConnection()
    {
        try
        {
            Debug.Log("Try to connect to server at " );
            socket.Connect(serverEP);
            Debug.Log("Connected to server at " );
            requestManager.AddPendingSocket(socket);
        }
        catch(Exception e)
        {
            Debug.Log("error connecting to server " + e.ToString());
            Disconnect(socket);
        }
    }
    
    public void StopThread()
    {
        if(connectThread != null)
            connectThread.Abort();
    }

    private void OnDestroy()
    {
        StopThread();
    }
}
