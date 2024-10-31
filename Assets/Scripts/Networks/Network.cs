using System;
using System.Net;
using System.Net.Sockets;
using System.Text;
using UnityEngine;

public abstract class Network : MonoBehaviour
{
    protected Socket socket;
    protected int port = 11000;
    protected IPEndPoint serverEP;

    public static void Disconnect(Socket _socket)
        {
            if (_socket != null)
            {
                // shutdown client socket
                try
                {
                    _socket.Shutdown(SocketShutdown.Both);
                }
                catch (Exception e)
                {
                    Console.WriteLine("error " + e.ToString());
                }
                finally
                {
                    _socket.Close();
                }
            }

            if (_socket != null)
            {
                // server socket : no shutdown necessary
                _socket.Close();
            }
        }
    
    public static void SendMessage(byte[] request, Socket _socket)
    {
        try
        {
            _socket.Send(request);
        }
        catch (Exception e)
        {
            Console.WriteLine("error sending message : " + e.ToString());
        }
    }
    public static void ReceiveMessage(byte[] content, Socket _socket)
    {
        try
        {
            _socket.Receive(content);
            
        }
        catch (Exception e)
        {
            Console.WriteLine("error receiving message : " + e.ToString());
        }
    }
}
