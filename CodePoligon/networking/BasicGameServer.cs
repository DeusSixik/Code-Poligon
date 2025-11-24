using CodePoligon.networking.connection;
using CodePoligon.networking.packets;
using CodePoligon.serializers.byteBuffers;
using Steamworks;
using Steamworks.Data;
using Unigine;

namespace CodePoligon.networking;

public class BasicGameServer : DedicatedServer
{
    public readonly EventInvoker<Connection, ConnectionInfo, SteamConnectionClient> PlayerConnectingEvent = new();
    public readonly EventInvoker<Connection, ConnectionInfo, SteamConnectionClient> PlayerConnectedEvent = new();
    public readonly EventInvoker<Connection, ConnectionInfo, SteamConnectionClient> PlayerDisconnectedEvent = new();

    public ServerSocketManager? SocketManager { get; protected set; }

    public BasicGameServer(ushort port) : base(port)
    {
    }

    public override void StartServer()
    {
        if (IsRunning || Instance == this)
            throw new InvalidOperationException("Server already started");

        SetInstance();

        try
        {
            SocketManager = SteamNetworkingSockets.CreateNormalSocket<ServerSocketManager>(NetAddress.AnyIp(Port));
            SocketManager.Server = this;
            
            InitLoopAndThread("Server Thread");

            Log.MessageLine($"[Server] Started on port {Port}");
        }
        catch (Exception ex)
        {
            OnServerError(ErrorsType.OnStart, ex);
            NullInstance();
            throw;
        }
    }

    protected override void ServerLoop(CancellationToken token)
    {
        try
        {
            Log.MessageLine($"[Server]: Listening on port {Port}");
            ServerStartedEvent.Run(this);
            while (!token.IsCancellationRequested)
            {
                SocketManager?.Receive();
                Thread.Sleep(1);
            }
        }
        catch (Exception e)
        {
            OnServerError(ErrorsType.OnLoop, e);
        }
        finally
        {
            Cleanup();
        }
    }

    public override void StopServer()
    {
        if (!IsRunning)
            return;

        IsRunning = false;
        CancellationSource?.Cancel();

        try
        {
            if (ServerThread != null && ServerThread.IsAlive)
            {
                if (!ServerThread.Join(5000))
                {
                    // Поток сервера не завершился вовремя — можно залогировать
                    Log.WarningLine("[Server] Server thread did not stop in time.");
                }
            }
        }
        catch (Exception ex)
        {
            OnServerError(ErrorsType.OnStop, ex);
        }

        Cleanup();
        NullInstance();
    }

    public override void Cleanup()
    {
        if (SocketManager == null)
            return;

        try
        {
            SocketManager.Close();
        }
        catch (Exception ex)
        {
            OnServerError(ErrorsType.OnStop, ex);
        }
        finally
        {
            SocketManager = null;
        }

        ServerStoppedEvent.Run(this);
    }

    public override void OnMessageReceive(IConnectionClient? player, IByteBuffer buffer, SteamId steamId)
    {
        if (player == null)
            return;

        if (!ProtocolConstants.IsValidatePacket(buffer))
        {
            CloseConnection(player, "[Server] Unsupported packet protocol!");
            return;
        }

        BaseNetworkPacket? packet = PacketRegistry.CreateC2S(buffer.ReadUInt16(), buffer);
        if (packet == null)
        {
            CloseConnection(player, "[Server] Invalid packet!");
            return;
        }

        if (player.GetClientData()[0] is SteamId id && id.Value != steamId.Value)
            player.GetClientData()[0] = steamId;
        
        try
        {
            packet.Deserialize(buffer);
            packet.Handle(player);
        }
        catch (Exception e)
        {
            OnServerError(ErrorsType.OnReceive, e);
            CloseConnection(player, $"[Server] {ErrorsType.OnReceive}, {e}");
        }
    }

    public class ServerSocketManager : SocketManager
    {
        public BasicGameServer Server { get; set; } = null!;

        public override void OnConnecting(Connection connection, ConnectionInfo info)
        {
            base.OnConnecting(connection, info);
            var tempClient = new SteamConnectionClient(connection, info, Server);
            Server.PlayerConnectingEvent.Run(connection, info, tempClient);
            if (Server.OnConnecting(tempClient))
                connection.Accept();
            else tempClient.CloseConnection("[Server] Connection rejected.");
        }

        public override void OnConnected(Connection connection, ConnectionInfo info)
        {
            base.OnConnected(connection, info);
            SteamConnectionClient player = new SteamConnectionClient(connection, info, Server);
            Server.AddPlayer(player);
            Server.OnConnected(player);
            Server.PlayerConnectedEvent.Run(connection, info, player);
        }

        public override void OnDisconnected(Connection connection, ConnectionInfo info)
        {
            base.OnDisconnected(connection, info);
            IConnectionClient? player = Server.RemovePlayer(connection.Id);
            if (player != null)
            {
                Server.OnDisconnected(player);
                Server.PlayerDisconnectedEvent.Run(connection, info, (SteamConnectionClient)player);
            }
        }

        public override void OnMessage(Connection connection, NetIdentity identity, IntPtr data, int size,
            long messageNum, long recvTime, int channel)
        {
            base.OnMessage(connection, identity, data, size, messageNum, recvTime, channel);
            unsafe
            {
                IConnectionClient? player = Server.GetPlayer(connection.Id);
                if (player == null)
                    return;

                DynamicByteBuffer buffer = ByteBufferPools.Concurrent.Rent();
                buffer.WriteBytes(new ReadOnlySpan<byte>(data.ToPointer(), size));
                
                try
                {
                    Server.OnMessageReceive(player, buffer, identity.SteamId);
                }
                finally
                {
                    ByteBufferPools.Concurrent.Return(buffer);
                }
            }
        }
    }
}