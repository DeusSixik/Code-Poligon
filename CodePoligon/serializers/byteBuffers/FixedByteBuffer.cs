using System.Buffers.Binary;
using System.Runtime.CompilerServices;
using System.Text;

namespace CodePoligon.serializers.byteBuffers;

public class FixedByteBuffer : IByteBuffer
{
    public const int DefaultCapacity = 256;

    protected readonly byte[] Buffer;
    protected int WritePos;
    protected int ReadPos;

    public int Capacity => Buffer.Length;
    public int BytesWritten => WritePos;
    public int BytesRemaining => Capacity - WritePos;
    public int BytesAvailable => WritePos - ReadPos;

    public FixedByteBuffer(int capacity = DefaultCapacity)
    {
        if (capacity <= 0) throw new ArgumentOutOfRangeException(nameof(capacity));
        Buffer = new byte[capacity];
    }

    public FixedByteBuffer(byte[] buffer)
    {
        Buffer = buffer ?? throw new ArgumentNullException(nameof(buffer));
    }
    
    public void Clear()
    {
        WritePos = 0;
        ReadPos = 0;
    }

    public void ResetWrite() => WritePos = 0;
    public void ResetRead() => ReadPos = 0;


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void WriteByte(byte value)
    {
        EnsureCapacity(WritePos, 1);
        Buffer[WritePos++] = value;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void WriteInt16(short value)
    {
        EnsureCapacity(WritePos, 2);
        BinaryPrimitives.WriteInt16LittleEndian(Buffer.AsSpan(WritePos, 2), value);
        WritePos += 2;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void WriteUInt16(ushort value)
    {
        EnsureCapacity(WritePos, 2);
        BinaryPrimitives.WriteUInt16LittleEndian(Buffer.AsSpan(WritePos, 2), value);
        WritePos += 2;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void WriteInt32(int value)
    {
        EnsureCapacity(WritePos, 4);
        BinaryPrimitives.WriteInt32LittleEndian(Buffer.AsSpan(WritePos, 4), value);
        WritePos += 4;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void WriteUInt32(uint value)
    {
        EnsureCapacity(WritePos, 4);
        BinaryPrimitives.WriteUInt32LittleEndian(Buffer.AsSpan(WritePos, 4), value);
        WritePos += 4;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void WriteInt64(long value)
    {
        EnsureCapacity(WritePos, 8);
        BinaryPrimitives.WriteInt64LittleEndian(Buffer.AsSpan(WritePos, 8), value);
        WritePos += 8;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void WriteSingle(float value)
    {
        WriteInt32(Unsafe.As<float, int>(ref value));
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void WriteDouble(double value)
    {
        WriteInt64(Unsafe.As<double, long>(ref value));
    }

    public void WriteString(string? value)
    {
        if (value is null)
        {
            WriteInt16(-1);
            return;
        }

        int maxBytes = Encoding.UTF8.GetMaxByteCount(value.Length);
        EnsureCapacity(WritePos, 2 + maxBytes);

        int byteCount = Encoding.UTF8.GetBytes(value, Buffer.AsSpan(WritePos + 2));
        WriteInt16((short)byteCount);
        WritePos += byteCount;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public byte ReadByte()
    {
        EnsureAvailable(ReadPos, 1);
        return Buffer[ReadPos++];
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public short ReadInt16()
    {
        EnsureAvailable(ReadPos, 2);
        short value = BinaryPrimitives.ReadInt16LittleEndian(Buffer.AsSpan(ReadPos, 2));
        ReadPos += 2;
        return value;
    }

    public ushort ReadUInt16()
    {
        EnsureAvailable(ReadPos, 2);
        ushort value = BinaryPrimitives.ReadUInt16LittleEndian(Buffer.AsSpan(ReadPos, 2));
        ReadPos += 2;
        return value;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public int ReadInt32()
    {
        EnsureAvailable(ReadPos, 4);
        int value = BinaryPrimitives.ReadInt32LittleEndian(Buffer.AsSpan(ReadPos, 4));
        ReadPos += 4;
        return value;
    }

    public uint ReadUInt32()
    {
        EnsureAvailable(ReadPos, 4);
        uint value = BinaryPrimitives.ReadUInt32LittleEndian(Buffer.AsSpan(ReadPos, 4));
        ReadPos += 4;
        return value;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public long ReadInt64()
    {
        EnsureAvailable(ReadPos, 8);
        long value = BinaryPrimitives.ReadInt64LittleEndian(Buffer.AsSpan(ReadPos, 8));
        ReadPos += 8;
        return value;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public float ReadSingle()
    {
        int bits = ReadInt32();
        return Unsafe.As<int, float>(ref bits);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public double ReadDouble()
    {
        long bits = ReadInt64();
        return Unsafe.As<long, double>(ref bits);
    }

    public string ReadString()
    {
        short length = ReadInt16();
        if (length == -1) return null!;

        if (length < 0) throw new InvalidOperationException("Negative string length");

        EnsureAvailable(ReadPos, length);
        string str = Encoding.UTF8.GetString(Buffer, ReadPos, length);
        ReadPos += length;
        return str;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private void EnsureCapacity(int position, int required)
    {
        if ((uint)(position + required) > (uint)Buffer.Length)
            ThrowInsufficientCapacity();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private void EnsureAvailable(int position, int required)
    {
        if ((uint)(position + required) > (uint)WritePos)
            ThrowInsufficientData();
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void ThrowInsufficientCapacity() =>
        throw new InvalidOperationException("Buffer capacity exceeded");

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void ThrowInsufficientData() =>
        throw new InvalidOperationException("Not enough data to read");
    
    public ReadOnlySpan<byte> WrittenSpan => Buffer.AsSpan(0, WritePos);
    public ArraySegment<byte> WrittenSegment => new(Buffer, 0, WritePos);

    public byte[] ToArray() => WrittenSpan.ToArray();

    public ReadOnlySpan<byte> ToSpan() => WrittenSpan;

    public int CopyTo(Span<byte> destination)
    {
        int count = Math.Min(destination.Length, WritePos);
        WrittenSpan.Slice(0, count).CopyTo(destination);
        return count;
    }
}