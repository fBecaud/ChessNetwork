using System;
using System.Collections;
using System.Collections.Generic;
using System.Threading;
using UnityEngine;

public class ReceiveWrapper
{
    private readonly RequestManager requestManager;
    private readonly RequestManager.Client client;
    private readonly Thread thread;

    public ReceiveWrapper(RequestManager _requestManager, RequestManager.Client _client)
    {
        requestManager = _requestManager;
        client = _client;
        
        thread = new Thread(ThreadBody);
        StartThread();
    }

    public void StartThread()
    {
        if(!thread.IsAlive)
            thread.Start();
    }

    private void ThreadBody()
    {
        while (Thread.CurrentThread.IsAlive && client.Socket.Connected)
        {
            byte[] signatureBytes = new byte[RequestManager.SIGNATURE_SIZE];
            
            Network.ReceiveMessage(signatureBytes, client.Socket);
            ushort signature = BitConverter.ToUInt16(signatureBytes,0);

            if (signature != RequestManager.SIGNATURE)
            {
                Network.Disconnect(client.Socket);
                return;
            }
            
            requestManager.AddPendingReceive(client);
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
