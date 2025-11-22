using CodePoligon.serializers.byteBuffers;
using Unigine;

namespace CodePoligon.networking.packets;

public abstract class BaseC2SPacket : BaseNetworkPacket
{

    public void SendToServer()
    {
        var buff = ByteBufferPools.Concurrent.Rent();
        SendToServer(buff);
        ByteBufferPools.Concurrent.Return(buff);
    }

    public void SendToServer(IByteBuffer buffer)
    {
        IByteBuffer buff = ProtocolConstants.WritePacket(buffer, this);
        try
        {
            AbstractClient.Instance.Client.SendToServer(buff);
        }
        catch (Exception ex)
        {
            Log.ErrorLine($"[Client]: {ex}");
        }
    }
}