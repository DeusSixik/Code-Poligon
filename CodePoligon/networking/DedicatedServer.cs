using System.Collections.Concurrent;
using CodePoligon.networking.connection;
using CodePoligon.serializers.byteBuffers;
using Steamworks;
using Unigine;

namespace CodePoligon.networking;

public abstract class DedicatedServer : IDisposable
{
    public readonly EventInvoker<DedicatedServer> ServerStartedEvent = new();
    public readonly EventInvoker<DedicatedServer> ServerStoppedEvent = new();
    
    public static DedicatedServer? Instance { get; private set; }

    public volatile bool IsRunning;
    public ushort Port { get; protected set; }
    public Thread? ServerThread { get; protected set; }

    // Потокобезопасная коллекция игроков
    protected readonly ConcurrentDictionary<ulong, IConnectionClient> ConnectionClients = new();

    protected CancellationTokenSource? CancellationSource { get; private set; }

    protected DedicatedServer(ushort port) : this(port, Thread.CurrentThread)
    {
    }

    protected DedicatedServer(ushort port, Thread serverThread)
    {
        Port = port;
        ServerThread = serverThread;
    }

    public abstract void StartServer();

    protected abstract void ServerLoop(CancellationToken token);

    public abstract void StopServer();

    public virtual void Cleanup()
    {
    }

    public virtual void Dispose()
    {
        StopServer();
        CancellationSource?.Dispose();
        GC.SuppressFinalize(this);
    }

    protected void SetInstance() => Instance = this;

    protected static void NullInstance() => Instance = null;

    public virtual void OnServerError(ErrorsType type, Exception error)
    {
        Log.ErrorLine($"[Server][{type}] {error}");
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

    public virtual void OnMessageReceive(IConnectionClient? sender, IByteBuffer buffer, SteamId steamId)
    {
    }

    public virtual IReadOnlyCollection<IConnectionClient> GetPlayers() => ConnectionClients.Values.ToList();

    public virtual void AddPlayer(IConnectionClient client)
        => ConnectionClients[client.Id] = client;

    public virtual bool RemovePlayer(IConnectionClient client)
        => ConnectionClients.TryRemove(client.Id, out _);

    public virtual IConnectionClient? RemovePlayer(ulong playerId)
    {
        ConnectionClients.TryRemove(playerId, out var client);
        return client;
    }

    public virtual IConnectionClient? GetPlayer(ulong playerId)
    {
        ConnectionClients.TryGetValue(playerId, out var client);
        return client;
    }

    public virtual void CloseConnection(IConnectionClient client, string debugMessage = "")
    {
        try
        {
            client.CloseConnection(debugMessage);
        }
        finally
        {
            RemovePlayer(client);
        }
    }

    protected void InitLoopAndThread(string threadName)
    {
        if (IsRunning)
            throw new InvalidOperationException("Server already running");

        CancellationSource = new CancellationTokenSource();
        IsRunning = true;

        ServerThread = new Thread(() => ServerLoop(CancellationSource.Token))
        {
            Name = threadName,
            IsBackground = true
        };
        ServerThread.Start();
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