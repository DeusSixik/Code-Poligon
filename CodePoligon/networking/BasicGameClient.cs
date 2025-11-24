using CodePoligon.networking.connection;
using CodePoligon.serializers.byteBuffers;
using Steamworks;
using Steamworks.Data;
using Unigine;

namespace CodePoligon.networking;

public class BasicGameClient : AbstractClient
{
    
    public readonly EventInvoker<ConnectionInfo> ConnectEvent =  new();
    public readonly EventInvoker<ConnectionInfo> ConnectingEvent = new();
    public readonly EventInvoker<ConnectionInfo> ConnectingChangeEvent = new();
    public readonly EventInvoker<ConnectionInfo> DisconnectEvent = new();
    
    public ClientConnectionManager? ConnectionManager { get; protected set; }

    // TCS для ожидания результата Connect()
    private TaskCompletionSource<bool>? _connectTcs;

    public BasicGameClient() : this(Thread.CurrentThread) { }

    public BasicGameClient(Thread clientThread) : base(clientThread)
    {
    }

    public override Task<bool> Connect(string host = "127.0.0.1", ushort port = 21893)
    {
        // Уже есть активное соединение
        if (ConnectionManager is { Connected: true })
            return Task.FromResult(true);

        _connectTcs = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);

        try
        {
            ConnectionManager = SteamNetworkingSockets.ConnectNormal<ClientConnectionManager>(NetAddress.From(host, port));
            ConnectionManager.Client = this;

            Log.MessageLine($"[Client] Connecting to server {host}:{port}...");
        }
        catch (Exception ex)
        {
            Log.ErrorLine($"[Client] Failed to start connection: {ex}");
            _connectTcs.TrySetResult(false);
        }

        return _connectTcs.Task;
    }

    protected override void ClientLoop(CancellationToken token)
    {
        IsRunning = true;

        while (!token.IsCancellationRequested)
        {
            try
            {
                ConnectionManager?.Receive();
            }
            catch (Exception ex)
            {
                Log.ErrorLine($"[Client] Exception in client loop: {ex}");
                // При желании здесь можно инициировать Disconnect()
            }

            // Чтоб не крутить 100% CPU
            Thread.Sleep(1);
        }

        IsRunning = false;
    }

    public override void Disconnect()
    {
        try
        {
            if (ConnectionManager is { Connected: true })
            {
                Log.MessageLine("[Client] Disconnecting from server...");
                ConnectionManager.Close();
            }
        }
        catch (Exception ex)
        {
            Log.ErrorLine($"[Client] Exception on disconnect: {ex}");
        }
        finally
        {
            ConnectionManager = null;
            Client = null;
        }
    }

    protected override void OnBeforeDispose()
    {
        // Можно доп. логирование или уведомления
        Log.MessageLine("[Client] Disposing GameClient...");
    }

    public class ClientConnectionManager : ConnectionManager
    {
        public BasicGameClient Client { get; set; } = null!;

        public override void OnConnectionChanged(ConnectionInfo info)
        {
            base.OnConnectionChanged(info);
            Client.ConnectingChangeEvent.Run(info);
        }

        public override void OnConnecting(ConnectionInfo info)
        {
            base.OnConnecting(info);
            Log.MessageLine($"[Client] Connecting to server...");
            Client.ConnectingEvent.Run(info);
        }

        public override void OnConnected(ConnectionInfo info)
        {
            base.OnConnected(info);

            Log.MessageLine($"[Client] Connected to server!");
            Client.Client = new SteamLocalConnectionClient(Connection);
            Client._connectTcs?.TrySetResult(true);
            Client.ConnectEvent.Run(info);
        }

        public override void OnDisconnected(ConnectionInfo info)
        {
            base.OnDisconnected(info);

            Log.MessageLine($"[Client] Disconnected: {info.State}");

            Client.Client = null;
            Client.ConnectionManager = null;

            // Если Connect ещё ждет результат — сообщаем, что не получилось
            Client._connectTcs?.TrySetResult(false);
            Client.DisconnectEvent.Run(info);
        }

        public override void OnMessage(IntPtr data, int size, long messageNum, long recvTime, int channel)
        {
            unsafe
            {
                base.OnMessage(data, size, messageNum, recvTime, channel);

                if (Client.Client == null)
                    throw new NullReferenceException("Client connection is null!");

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