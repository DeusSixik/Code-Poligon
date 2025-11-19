using CodePoligon.networking.connection;
using CodePoligon.serializers.byteBuffers;

namespace CodePoligon.networking.packets;

public abstract class BaseS2CPacket : BaseNetworkPacket
{

    public void SendAll(DedicatedServer server)
    {
        DynamicByteBuffer buff = ByteBufferPools.Concurrent.Rent();
        SendAll(server, buff);
        ByteBufferPools.Concurrent.Return(buff);
    }
    
    public void SendAll(DedicatedServer server, IByteBuffer buffer)
    {
        IByteBuffer buff = ProtocolConstants.WritePacket(buffer, this);
        
        foreach (var connectionClient in server.GetPlayers())
        {
            try
            {
                connectionClient.SendToClient(buff);
            }
            catch (Exception e)
            {
                server.OnServerError(DedicatedServer.ErrorsType.OnSendPacket, e);
            }
        }
    }
    
    public void SendTo(IConnectionClient client)
    {
        DynamicByteBuffer buff = ByteBufferPools.Concurrent.Rent();
        SendTo(client, buff);
        ByteBufferPools.Concurrent.Return(buff);   
    }    
    
    public void SendTo(IConnectionClient client, IByteBuffer buffer)
    {
        try
        {
            client.SendToClient(ProtocolConstants.WritePacket(buffer, this));
        }
        catch (Exception e)
        {
            client.Server.OnServerError(DedicatedServer.ErrorsType.OnSendPacket, e);
        }
    }
}