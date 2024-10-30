using System;
using System.Collections;
using System.Collections.Generic;
using System.Net;
using System.Net.Sockets;
using UnityEngine;

public class ServerNetwork : MonoBehaviour
{
    
        
        private Socket socket;
        private int port = 11000;
        private IPEndPoint localEP;
        private List<Socket> clientSockets = new List<Socket>();

        public ServerNetwork()
        {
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

            try
            {
                Console.WriteLine("Waiting for a connection...");
                // blocking instruction
                clientSockets.Add(socket.Accept());

                Console.WriteLine("Accepted Client !");
            }
            catch(Exception e)
            {
                Console.WriteLine("error " + e.ToString());
                Disconnect();
            }
        }

        public void Disconnect()
        {
            if (clientSockets.Count != 0)
            {
                // shutdown client socket
                try
                {
                    clientSockets[0].Shutdown(SocketShutdown.Both);
                }
                catch (Exception e)
                {
                    Console.WriteLine("error " + e.ToString());
                }
                finally
                {
                    clientSockets[0].Close();
                }
            }

            if (socket != null)
            {
                // server socket : no shutdown necessary
                socket.Close();
            }
        }

        public void SendMessage(byte[] request)
        {
            try
            {
                clientSockets[0].Send(request);
            }
            catch (Exception e)
            {
                Console.WriteLine("error sending message : " + e.ToString());
            }
        }
        public void ReceiveMessage(byte[] content)
        {
            try
            {
                clientSockets[0].Receive(content);
                
            }
            catch (Exception e)
            {
                Console.WriteLine("error receiving message : " + e.ToString());
            }
        }
        
        public void Update()
        {
            
        }
    
}
