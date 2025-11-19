using CodePoligon.networking.connection;

namespace CodePoligon.networking;

public abstract class AbstractClient : IDisposable
{
    public static AbstractClient Instance { get; private set; }
    
    public volatile bool IsRunning = false;
    public Thread ClientThread { get; protected set; }

    public IConnectionClient? Client { get; protected set; }

    
    public AbstractClient(Thread clientThread)
    {
        this.ClientThread = clientThread;
    }
    
    public abstract Task<bool> Connect(string host = "127.0.0.1", ushort port = 21893);

    public abstract void StartClient();
    
    public abstract void ClientLoop();
    
    public abstract void Disconnect();

    public abstract void Dispose();

    public void SetInstance() => Instance = this;
    
    public static void ClearInstance() => Instance = null;
}