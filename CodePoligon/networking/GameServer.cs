using CodePoligon.networking.connection;
using CodePoligon.networking.packets;
using CodePoligon.serializers.byteBuffers;
using Steamworks;
using Steamworks.Data;
using Unigine;

namespace CodePoligon.networking;

public class GameServer : DedicatedServer
{
    public ServerSocketManager SocketManager { get; protected set; }

    public GameServer(ushort port) : base(port)
    {
    }

    public override void StartServer()
    {
        if (IsRunning || Instance == this) throw new InvalidOperationException("Server already started");
        SetInstance();
        SocketManager = SteamNetworkingSockets.CreateNormalSocket<ServerSocketManager>(NetAddress.AnyIp(Port));
        SocketManager.Server = this;
        ServerThread = new Thread(ServerLoop)
        {
            Name = "Server Thread",
            IsBackground = true
        };
        ServerThread.Start();
    }

    protected override void ServerLoop()
    {
        try
        {
            Log.MessageLine($"[Server]: Listening on port {Port}");

            IsRunning = true;

            while (IsRunning)
                SocketManager.Receive();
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
        if(!IsRunning) return;
        IsRunning = false;
        ServerThread.Join(5000);
        Cleanup();
        NullInstance();
    }

    public override void Cleanup()
    {
        if(SocketManager == null) return;
        SocketManager.Close();
        SocketManager = null;
    }

    public override void OnMessageReceive(IConnectionClient? player, IByteBuffer buffer)
    {
        if(player == null) return;
        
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
        public DedicatedServer Server { get; set; }

        public override void OnConnecting(Connection connection, ConnectionInfo info)
        {
            if (Server.OnConnecting(new SteamConnectionClient(connection, Server)))
                connection.Accept();
        }

        public override void OnConnected(Connection connection, ConnectionInfo info)
        {
            base.OnConnected(connection, info);
            SteamConnectionClient player = new SteamConnectionClient(connection, Server);
            Server.AddPlayer(player);
            Server.OnConnected(player);
        }

        public override void OnDisconnected(Connection connection, ConnectionInfo info)
        {
            base.OnDisconnected(connection, info);
            IConnectionClient? player = Server.RemovePlayer(connection.Id);
            if (player != null)
                Server.OnDisconnected(player);
        }

        public override void OnMessage(Connection connection, NetIdentity identity, IntPtr data, int size,
            long messageNum, long recvTime, int channel)
        {
            unsafe
            {
                IConnectionClient? player = Server.GetPlayer(connection.Id);
                if (player == null) return;

                DynamicByteBuffer buffer = ByteBufferPools.Concurrent.Rent();
                buffer.WriteBytes(new ReadOnlySpan<byte>(data.ToPointer(), size));
                try
                {
                    Server.OnMessageReceive(player, buffer);
                }
                finally
                {
                    ByteBufferPools.Concurrent.Return(buffer);
                }
            }
        }
    }
}