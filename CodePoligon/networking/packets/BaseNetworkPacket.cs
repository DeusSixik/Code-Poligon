using CodePoligon.networking.connection;
using CodePoligon.serializers.byteBuffers;

namespace CodePoligon.networking.packets;

public abstract class BaseNetworkPacket
{
    public IByteBuffer? Buffer { get; set; }

    protected BaseNetworkPacket() { }

    public void Deserialize(IByteBuffer buffer)
    {
        Buffer = buffer ?? throw new ArgumentNullException(nameof(buffer));
        OnDeserialize(buffer);
    }
    
    protected abstract void OnDeserialize(IByteBuffer buffer);
    public abstract void Serialize(IByteBuffer buffer);
    public abstract void Handle(IConnectionClient connection);
}