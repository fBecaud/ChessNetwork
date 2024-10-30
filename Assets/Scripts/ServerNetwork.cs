using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Sockets;
using System.Threading;
using UnityEngine;

public class ServerNetwork : Network
{
        private Socket socket;
        private int port = 11000;
        private IPEndPoint localEP;
        private RequestManager requestManager;

        private Thread acceptThread;

        public ServerNetwork( RequestManager _requestManager )
        {
            requestManager = _requestManager;
            
            // Getting host name 
            string host = Dns.GetHostName(); 
      
            // Getting ip address using host name 
            IPHostEntry ip = Dns.GetHostEntry("localhost"); 
            Console.WriteLine(ip.AddressList[1].ToString()); 
            
            localEP = new IPEndPoint(ip.AddressList[1], port);
            socket = new Socket(ip.AddressList[1].AddressFamily, SocketType.Stream, ProtocolType.Tcp);
        }

        public void Start()
        {
            Console.WriteLine("Starting Server");
            socket.Bind(localEP);
            socket.Listen(10);

            acceptThread = new Thread(ThreadBody);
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
                Console.WriteLine("Waiting for a connection...");
                // blocking instruction
                requestManager.AddPendingSocket(socket.Accept());

                Console.WriteLine("Accepted Client !");
            }
            catch(Exception e)
            {
                Console.WriteLine("error " + e.ToString());
                Disconnect(socket);
            }
        }
        
        public void StopThread()
        {
            if(acceptThread.IsAlive)
                acceptThread.Abort();
        }

        private void OnDestroy()
        {
            StopThread();
        }
}
