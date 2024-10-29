using System;
using System.Collections;
using System.Collections.Generic;
using System.Net;
using System.Net.Sockets;
using System.Text;
using UnityEngine;

public class Network : MonoBehaviour
{
    protected Socket socket;
    protected int port = 11000;
    protected IPEndPoint serverEP;

    protected virtual void CreateSocket(string IP){}
    
    public void SendMessage(string _message, Socket _socket)
    {
        byte[] msg = Encoding.ASCII.GetBytes(_message);
        try
        {
            _socket.Send(msg);
        }
        catch(Exception e)
        {
            Console.WriteLine("error sending message : " + e.ToString());
        }
    }

    public string ReceiveMessage(Socket _socket)
    {
        try
        {
            byte[] messageReceived = new byte[1024];
            int nbBytes = _socket.Receive(messageReceived);
            return Encoding.ASCII.GetString(messageReceived, 0, nbBytes);
        }
        catch(Exception e)
        {
            Console.WriteLine("error receiving message : " + e.ToString());
        }
        return String.Empty;
    }
}
