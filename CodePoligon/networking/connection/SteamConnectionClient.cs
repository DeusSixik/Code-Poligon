using CodePoligon.serializers.byteBuffers;
using Steamworks;
using Steamworks.Data;
using Unigine;

namespace CodePoligon.networking.connection;

public class SteamConnectionClient : IConnectionClient
{
    public ulong Id { get; }
    public string ConnectionName { get; }
    public long UserData { get; }
    
    public DedicatedServer? Server { get; }

    protected object[] Data = new object[2];
    
    public Connection Connection { get; protected set; }
    public ConnectionInfo ConnectionInfo { get; protected set; }

    public SteamConnectionClient(Connection connection, ConnectionInfo info, DedicatedServer? server = null)
    {
        Id = connection.Id;
        ConnectionName = connection.ConnectionName;
        UserData = connection.UserData;
        Connection = connection;
        ConnectionInfo = info;
        Server = server;

        Data[0] = new SteamId();
    }

    public virtual void CloseConnection(string message = "")
    {
        Connection.Close(debugString: message);
        
        if(!message.Any()) return;
        Log.WarningLine(message);
    }
    

    public virtual void SendToServer(IByteBuffer buffer) => Connection.SendMessage(buffer.ToArray());

    public virtual void SendToClient(IByteBuffer buffer) => Connection.SendMessage(buffer.ToArray());

    public object[] GetClientData() => Data;
}