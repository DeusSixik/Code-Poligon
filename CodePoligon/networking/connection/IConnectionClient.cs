using CodePoligon.networking.packets;
using CodePoligon.serializers.byteBuffers;
using Steamworks;

namespace CodePoligon.networking.connection;

public interface IConnectionClient
{
    ulong Id { get; }

    string ConnectionName { get; }

    long UserData { get; }

    object[] GetClientData() => [];

    void SendToServer(IByteBuffer buffer);

    void SendToClient(IByteBuffer buffer);

    DedicatedServer? Server { get; }

    void CloseConnection(string message = "");

    public static void OnMessageReceive(IConnectionClient client, IByteBuffer buffer)
    {
        if (!ProtocolConstants.IsValidatePacket(buffer))
        {
            client.CloseConnection("[Client] Unsupported packet protocol!");
            return;
        }
        
        BaseNetworkPacket? packet = PacketRegistry.CreateS2C(buffer.ReadUInt16(), buffer);
        if (packet == null)
        {
            client.CloseConnection("[Client] Invalid packet!");
            return;
        }
        
        try
        {
            packet.Deserialize(buffer);
            packet.Handle(client);
        }
        catch (Exception e)
        {
            client.CloseConnection($"{DedicatedServer.ErrorsType.OnReceive}, {e}");
        }
    }
}