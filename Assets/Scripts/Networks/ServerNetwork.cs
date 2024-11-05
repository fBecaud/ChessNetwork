using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Sockets;
using System.Threading;
using UnityEngine;

public class ServerNetwork : Network
{
    [SerializeField] private ServerRequestManager requestManager;

    private IPEndPoint localEP;

    private Thread acceptThread;

    public ServerNetwork()
    {
        // Getting host name 
        string host = Dns.GetHostName();

        // Getting ip address using host name 
        IPHostEntry ip = Dns.GetHostEntry(host);
        IPAddress chosenIP = Get1stIPv4(ip);
        
        //IPHostEntry ip = Dns.GetHostEntry("localhost");
        //IPAddress chosenIP = ip.AddressList[1];

        Debug.Log(chosenIP.ToString());

        localEP = new IPEndPoint(chosenIP, port);
        socket = new Socket(chosenIP.AddressFamily, SocketType.Stream, ProtocolType.Tcp);
    }

    public void Start()
    {
        Debug.Log("Starting Server");
        socket.Bind(localEP);
        socket.Listen(10);

        acceptThread = new Thread(ThreadBody);
        acceptThread.Start();
    }


    private void ThreadBody()
    {
        while (Thread.CurrentThread.IsAlive)
        {
            AcceptConnection();
        }
    }

    private void AcceptConnection()
    {
        try
        {
            Debug.Log("Waiting for a connection...");
            // blocking instruction
            Socket newSocket = socket.Accept();
            requestManager.AddPendingSocket(newSocket);

            Console.WriteLine("Accepted Client !");
        }
        catch (Exception e)
        {
            Debug.Log("error " + e.ToString());
            Disconnect(socket);
        }
    }

    public void StopThread()
    {
        if (acceptThread != null)
            acceptThread.Abort();
    }

    private void OnDestroy()
    {
        StopThread();
    }
}
