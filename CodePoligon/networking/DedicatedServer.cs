using CodePoligon.networking.connection;
using CodePoligon.serializers.byteBuffers;
using Unigine;

namespace CodePoligon.networking;

public abstract class DedicatedServer : IDisposable
{
    public static DedicatedServer? Instance { get; private set; }

    public volatile bool IsRunning = false;
    public ushort Port { get; protected set; }
    public Thread ServerThread { get; protected set; }

    protected List<IConnectionClient> ConnectionClients = new List<IConnectionClient>();
    
    public DedicatedServer(ushort port) : this(port, Thread.CurrentThread)
    {
    }

    public DedicatedServer(ushort port, Thread serverThread)
    {
        this.Port = port;
        ServerThread = serverThread;
    }

    public abstract void StartServer();
    
    protected abstract void ServerLoop();

    public abstract void StopServer();

    public virtual void Cleanup()
    {
    }

    public virtual void Dispose() => StopServer();

    public void SetInstance() => Instance = this;

    public static void NullInstance() => Instance = null;

    public virtual void OnServerError(ErrorsType type, Exception error)
    {
        Log.ErrorLine("[Server]: " + error.Message);
    }

    public virtual bool OnConnecting(IConnectionClient client)
    {
        return true;
    }

    public virtual void OnConnected(IConnectionClient client)
    {
    }

    public virtual void OnDisconnected(IConnectionClient client)
    {
    }

    public virtual void OnMessageReceive(IConnectionClient? sender, IByteBuffer buffer)
    {
        
    }

    public virtual List<IConnectionClient> GetPlayers() => ConnectionClients;
    
    public virtual void AddPlayer(IConnectionClient client) => ConnectionClients.Add(client);
    
    public virtual bool RemovePlayer(IConnectionClient client) => ConnectionClients.Remove(client);
    
    public virtual IConnectionClient? RemovePlayer(ulong playerId)
    {
        for (var i = 0; i < ConnectionClients.Count; i++)
        {
            if (ConnectionClients[i].Id != playerId) continue;
            
            IConnectionClient client = ConnectionClients[i];
            ConnectionClients.RemoveAt(i);
            return client;
        }

        return null;
    }

    public virtual IConnectionClient? GetPlayer(ulong playerId)
    {
        foreach (var client in ConnectionClients)
        {
            if (client.Id == playerId) return client;
        }

        return null;
    }

    public virtual void CloseConnection(IConnectionClient client, string debugMessage = "")
    {
        client.CloseConnection(debugMessage);
        RemovePlayer(client);
    }
    
    public enum ErrorsType
    {
        OnLoop,
        OnStart,
        OnStop,
        OnReceive,
        OnSendPacket
    }
}