using System;
using System.Collections;
using System.Collections.Generic;
using System.Threading;
using UnityEngine;

public class ReceiveWrapper : MonoBehaviour
{
    private readonly RequestManager requestManager;
    private readonly RequestManager.Player player;
    private readonly Thread thread;

    ReceiveWrapper(RequestManager _requestManager, RequestManager.Player _player)
    {
        requestManager = _requestManager;
        player = _player;
        
        thread = new Thread(ThreadBody);
        thread.Start();
    }

    private void ThreadBody()
    {
        while (Thread.CurrentThread.IsAlive)
        {
            byte[] signatureBytes = new byte[RequestManager.SIGNATURE_SIZE];
            
            Network.ReceiveMessage(signatureBytes, player.Socket);
            ushort signature = BitConverter.ToUInt16(signatureBytes,0);

            if (signature != RequestManager.SIGNATURE)
            {
                Network.Disconnect(player.Socket);
                return;
            }
            
            requestManager.AddPendingReceive(player);
        }
    }

    public void StopThread()
    {
        if(thread != null)
            thread.Abort();
    }

    private void OnDestroy()
    {
        StopThread();
    }
}
