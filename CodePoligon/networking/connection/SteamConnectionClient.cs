using CodePoligon.serializers.byteBuffers;
using Steamworks.Data;
using Unigine;

namespace CodePoligon.networking.connection;

public class SteamConnectionClient : IConnectionClient
{
    public ulong Id { get; }
    public string ConnectionName { get; }
    public long UserData { get; }
    
    public DedicatedServer? Server { get; }
    
    protected Connection _connection;

    public SteamConnectionClient(Connection connection, DedicatedServer? server = null)
    {
        Id = connection.Id;
        ConnectionName = connection.ConnectionName;
        UserData = connection.UserData;
        _connection = connection;
        Server = server;
    }

    public virtual void CloseConnection(string message = "")
    {
        _connection.Close(debugString: message);
        Log.WarningLine(message);
    }
    

    public virtual void SendToServer(IByteBuffer buffer)
    {
        _connection.SendMessage(buffer.ToArray());
    }

    public virtual void SendToClient(IByteBuffer buffer)
    {
        _connection.SendMessage(buffer.ToArray());
    }
}