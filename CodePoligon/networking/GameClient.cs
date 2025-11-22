using CodePoligon.networking.connection;
using CodePoligon.serializers.byteBuffers;
using Steamworks;
using Steamworks.Data;
using Unigine;
using Console = System.Console;

namespace CodePoligon.networking;

public class GameClient : AbstractClient
{
    public ClientConnectionManager? ConnectionManager { get; protected set; }
    public GameClient() : this(Thread.CurrentThread) {}
    
    public GameClient(Thread clientThread) : base(clientThread)
    {
    }
    
    public override Task<bool> Connect(string host = "127.0.0.1", ushort port = 21893)
    {
        var task = new TaskCompletionSource<bool>();
        Task.Run(async () =>
        {
            if (!IsRunning)
            {
                await Task.Delay(3000);

                if (!IsRunning)
                {
                    task.SetResult(false);
                    return;
                }
            }

            ConnectionManager = SteamNetworkingSockets.ConnectNormal<ClientConnectionManager>(NetAddress.From(host, port));
            ConnectionManager.Client = this;
            Log.MessageLine($"[Client] Connected to server {host}:{port}");
            task.SetResult(ConnectionManager.Connected);
        });
        return task.Task;
    }

    public override void StartClient()
    {
        SetInstance();
        ClientThread = new Thread(ClientLoop)
        {
            Name = "Client Thread",
            IsBackground = true
        };
        ClientThread.Start();
    }

    public override void ClientLoop()
    {
        IsRunning = true;
        while (IsRunning)
        {
            try
            {
                if (ConnectionManager != null)
                    ConnectionManager.Receive();
            }
            catch (Exception ex)
            {
                Log.ErrorLine($"[Client]: {ex}");
            }
        }

        IsRunning = false;
    }

    public override void Disconnect()
    {
        if (ConnectionManager != null && ConnectionManager.Connected)
            ConnectionManager.Close();
    }

    public override void Dispose()
    {
        Disconnect();
        IsRunning = false;
        ClientThread.Join(3000);
    }

    public class ClientConnectionManager : ConnectionManager
    {
        public GameClient Client { get; set; }
        
        public override void OnConnected(ConnectionInfo info)
        {
            base.OnConnected(info);
            Log.MessageLine($"[Client] Connected to server! {info.Identity.SteamId}");
            Client.Client = new SteamLocalConnectionClient(Connection);
        }

        public override void OnDisconnected(ConnectionInfo info)
        {
            base.OnDisconnected(info);
            Log.MessageLine($"[Client] Disconnected: {info.State}");
            Client.Client = null;
        }

        public override void OnMessage(IntPtr data, int size, long messageNum, long recvTime, int channel)
        {
            unsafe
            {
                base.OnMessage(data, size, messageNum, recvTime, channel);
            
                if(Client.Client == null) 
                    throw new NullReferenceException("Client is null!");
            
                DynamicByteBuffer buffer = ByteBufferPools.Concurrent.Rent();
                buffer.WriteBytes(new ReadOnlySpan<byte>(data.ToPointer(), size));
                try
                {
                    IConnectionClient.OnMessageReceive(Client.Client, buffer);
                }
                finally
                {
                    ByteBufferPools.Concurrent.Return(buffer);
                }
            }
        }
    }
}