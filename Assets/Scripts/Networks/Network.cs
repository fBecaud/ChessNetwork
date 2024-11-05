using Managers;
using System;
using System.Net;
using System.Net.Sockets;
using System.Text.RegularExpressions;
using UnityEngine;

public abstract class Network : MonoBehaviour
{
    protected Socket socket;
    protected int port = 11000;
    protected IPEndPoint serverEP;
    //Regex Pattern
    protected static string IPv4Pattern = "^((25[0-5]|(2[0-4]|1\\d|[1-9]|)\\d)\\.?\\b){4}$";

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
    public static IPAddress Get1stIPv4(IPHostEntry _ip)
    {
        Regex regex = new Regex(IPv4Pattern);

        // Define the Predicate using a lambda that checks if the IP matches the pattern
        Predicate<IPAddress> isValidIP = ipToTest => regex.IsMatch(ipToTest.ToString());

        // Use Find with the Predicate to get matching IP addresses
        return Array.Find(_ip.AddressList, isValidIP);
    }
}
