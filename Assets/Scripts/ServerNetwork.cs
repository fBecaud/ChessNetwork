using System.Net;
using System.Net.Sockets;

public class ServerNetwork : Network
{
    
    
    protected override void CreateSocket(string IP)
    {
        //create server socket
        IPHostEntry host = Dns.GetHostEntry("localhost");
        IPAddress ipAdress = host.AddressList[0];
        serverEP = new IPEndPoint(ipAdress, port);
        socket = new Socket(ipAdress.AddressFamily, SocketType.Stream, ProtocolType.Tcp);
    }
    
}
