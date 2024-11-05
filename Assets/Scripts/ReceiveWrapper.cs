using System;
using System.Collections;
using System.Collections.Generic;
using System.Net.Sockets;
using System.Threading;
using UnityEngine;

public class ReceiveWrapper
{
    private readonly RequestManager requestManager;
    private readonly Thread thread;
    private readonly Socket socket;
    private bool pendingReceiveLastMessage = false;

    public ReceiveWrapper(RequestManager _requestManager, Socket _socket)
    {
        requestManager = _requestManager;
        socket = _socket;
        
        thread = new Thread(ThreadBody);
        StartThread();
    }

    public void PauseReceive()
    {
        pendingReceiveLastMessage = true;
    }
    public void PlayReceive()
    {
        pendingReceiveLastMessage = false;
    }

    public void StartThread()
    {
        if(!thread.IsAlive)
            thread.Start();
    }

    private void ThreadBody()
    {
        while (Thread.CurrentThread.IsAlive && socket.Connected)
        {
            if (pendingReceiveLastMessage)
                return;
            
            byte[] signatureBytes = new byte[RequestManager.SIGNATURE_SIZE];
            
            Network.ReceiveMessage(signatureBytes, socket);
            ushort signature = BitConverter.ToUInt16(signatureBytes,0);

            if (signature != RequestManager.SIGNATURE)
            {
                Network.Disconnect(socket);
                return;
            }
            
            requestManager.AddPendingReceive(socket);
            pendingReceiveLastMessage = true;
        }
    }

    public void StopThread()
    {
        if(thread.IsAlive)
            thread.Abort();
    }

    private void OnDestroy()
    {
        StopThread();
    }
}
