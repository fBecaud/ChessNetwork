
using System;
using System.Net;
using System.Net.Sockets;
using System.Threading;
using UnityEngine;

public class ClientNetwork : Network
{
    [SerializeField] private ClientRequestManager requestManager;
    private Thread connectThread;
    public ClientNetwork()
    {
        
    }

    private void Start()
    {
        //Connect("localhost");
    }

    public void Connect(string IP)
    {
        // Getting host name 
        string host = Dns.GetHostName(); 
      
        // Getting ip address using host name 
        IPHostEntry ip = Dns.GetHostEntry(IP); 
        Console.WriteLine(ip.AddressList[0].ToString()); 
            
        serverEP = new IPEndPoint(ip.AddressList[0], port);
        IPAddress chosenIP = Get1stIPv4(ip);
        //IPAddress host = IPAddress.Parse("localhost");
        socket = new Socket(chosenIP.AddressFamily, SocketType.Stream, ProtocolType.Tcp);

        connectThread = new Thread(ThreadBody);
        connectThread.Start();
    }
    
    private void ThreadBody()
    {
        Connect();
    }

    private void Connect()
    {
        try
        {
            Debug.Log("Try to connect to server at " );
            socket.Connect(serverEP);
            Debug.Log("Connected to server at " );
            //requestManager.AddPendingSocket(socket.Accept());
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
