using CodePoligon.networking.connection;
using CodePoligon.networking.packets;
using CodePoligon.serializers.byteBuffers;

namespace CodePoligon;

public class PacketTests
{
    public static void Init()
    {
        PacketRegistry.RegisterS2C<TestPacketS2C>();
    }
}


public class TestPacketS2C : BaseS2CPacket
{
    private string name;
    private int pos;
    
    public TestPacketS2C() { }
    
    public TestPacketS2C(string name, int pos)
    {
        this.name = name;
        this.pos = pos;
    }

    protected override void OnDeserialize(IByteBuffer buffer)
    {
        this.name = buffer.ReadString();
        this.pos = buffer.ReadInt32();
    }

    public override void Serialize(IByteBuffer buffer)
    {
        buffer.WriteString(name);
        buffer.WriteInt32(pos);
    }

    public override void Handle(IConnectionClient connection)
    {
        Console.WriteLine($"{name} : {pos}");
    }
}