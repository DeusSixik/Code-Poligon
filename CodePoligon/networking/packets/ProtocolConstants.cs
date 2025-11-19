using CodePoligon.serializers.byteBuffers;

namespace CodePoligon.networking.packets;

public class ProtocolConstants
{
    public const uint MagicHeader = 0xDEADC0DE; 
    
    public const byte ProtocolVersion = 1;
    
    public static IByteBuffer BeginPacket(IByteBuffer buffer, BaseNetworkPacket packet)
    {
        buffer.WriteUInt32(MagicHeader);
        buffer.WriteByte(ProtocolVersion);
        buffer.WriteUInt16(PacketRegistry.GetPacketId(packet.GetType()));
        packet.Serialize(buffer);
        return buffer;
    }

    public static IByteBuffer WritePacket(IByteBuffer buffer, BaseNetworkPacket packet)
    {
       return BeginPacket(buffer, packet);
    }

    public static bool IsValidatePacket(IByteBuffer buffer)
    {
        try
        {
            uint header = buffer.ReadUInt32();
            byte protocol = buffer.ReadByte();
            return header == MagicHeader && protocol == ProtocolVersion;
        }
        catch (Exception e)
        {
            // ignored
        }

        return false;
    }
}