using CodePoligon.serializers.byteBuffers;

namespace CodePoligon.networking.packets;

public class NetworkPacketWrapper(ushort packetId, BaseNetworkPacket packet)
{
    public ushort PacketId { get; } = packetId;
    public BaseNetworkPacket Packet { get; } = packet;
    
    public IByteBuffer BeginPacket(IByteBuffer buffer)
    {
        buffer.WriteUInt32(ProtocolConstants.MagicHeader);
        buffer.WriteByte(ProtocolConstants.ProtocolVersion);
        buffer.WriteUInt16(PacketId);
        Packet.Serialize(buffer);
        return buffer;
    }
}