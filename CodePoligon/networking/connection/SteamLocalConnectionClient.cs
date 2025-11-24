using CodePoligon.serializers.byteBuffers;
using Steamworks.Data;

namespace CodePoligon.networking.connection;

public class SteamLocalConnectionClient(Connection connection) : SteamConnectionClient(connection, null)
{
    public override void SendToClient(IByteBuffer buffer) 
        => throw new InvalidOperationException("Cannot send to client from client side");
}