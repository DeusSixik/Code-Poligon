namespace CodePoligon.serializers.byteBuffers;

public interface IByteBuffer
{
    void WriteByte(byte value);

    void WriteInt16(short value);

    void WriteUInt16(ushort value);

    void WriteInt32(int value);

    void WriteUInt32(uint value);

    void WriteInt64(long value);

    void WriteSingle(float value);

    void WriteDouble(double value);

    void WriteString(string? value);

    byte ReadByte();

    short ReadInt16();
    
    ushort ReadUInt16();

    int ReadInt32();
    
    uint ReadUInt32();

    long ReadInt64();

    float ReadSingle();

    double ReadDouble();

    string ReadString();

    int CopyTo(Span<byte> destination);

    byte[] ToArray();
    
    ReadOnlySpan<byte> ToSpan();
}