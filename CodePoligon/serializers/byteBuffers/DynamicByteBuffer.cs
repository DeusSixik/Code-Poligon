using System.Buffers;
using System.Buffers.Binary;
using System.Runtime.CompilerServices;
using System.Text;

namespace CodePoligon.serializers.byteBuffers;

public sealed class DynamicByteBuffer : IDisposable, IByteBuffer
{
    private const int DefaultInitialCapacity = 256;
    private const int MaxArrayPoolSize = 1024 * 1024;

    public byte[] _buffer;
    public int _writePos;
    public int _readPos;

    private readonly bool _isPooled;

    public int Capacity => _buffer.Length;
    public int BytesWritten => _writePos;
    public int BytesAvailable => _writePos - _readPos;
    public ReadOnlySpan<byte> WrittenSpan => _buffer.AsSpan(0, _writePos);

    public DynamicByteBuffer(int initialCapacity = DefaultInitialCapacity, bool useArrayPool = true)
    {
        if (initialCapacity <= 0) initialCapacity = DefaultInitialCapacity;

        if (useArrayPool && initialCapacity <= MaxArrayPoolSize)
        {
            _buffer = ArrayPool<byte>.Shared.Rent(initialCapacity);
            _isPooled = true;
        }
        else
        {
            _buffer = new byte[initialCapacity];
            _isPooled = false;
        }
    }

    public DynamicByteBuffer(byte[] existingBuffer, bool takeOwnership = false)
    {
        _buffer = existingBuffer ?? throw new ArgumentNullException(nameof(existingBuffer));
        _isPooled = !takeOwnership;
    }

    public void Dispose()
    {
        if (_isPooled && _buffer != null)
        {
            ArrayPool<byte>.Shared.Return(_buffer, clearArray: false);
            _buffer = null!;
        }
    }

    public void Clear()
    {
        _writePos = 0;
        _readPos = 0;
    }

    public void ResetWrite() => _writePos = 0;
    public void ResetRead() => _readPos = 0;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private void EnsureCapacity(int additionalBytes)
    {
        int required = _writePos + additionalBytes;
        if (required > _buffer.Length)
            Grow(required);
    }

    private void Grow(int requiredCapacity)
    {
        int newCapacity = Math.Max(_buffer.Length * 2, requiredCapacity);
        newCapacity = Math.Max(newCapacity, DefaultInitialCapacity);

        byte[] newBuffer;
        if (_isPooled && newCapacity <= MaxArrayPoolSize)
        {
            newBuffer = ArrayPool<byte>.Shared.Rent(newCapacity);
        }
        else
        {
            newBuffer = new byte[newCapacity];
        }

        _buffer.AsSpan(0, _writePos).CopyTo(newBuffer);
        if (_isPooled)
            ArrayPool<byte>.Shared.Return(_buffer, clearArray: false);

        _buffer = newBuffer;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void WriteByte(byte value)
    {
        EnsureCapacity(1);
        _buffer[_writePos++] = value;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void WriteInt16(short value)
    {
        EnsureCapacity(2);
        BinaryPrimitives.WriteInt16LittleEndian(_buffer.AsSpan(_writePos, 2), value);
        _writePos += 2;
    }
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void WriteInt16(ushort value)
    {
        EnsureCapacity(2);
        BinaryPrimitives.TryWriteUInt16LittleEndian(_buffer.AsSpan(_writePos, 2), value);
        _writePos += 2;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void WriteUInt16(ushort value)
    {
        EnsureCapacity(2);
        BinaryPrimitives.WriteUInt16LittleEndian(_buffer.AsSpan(_writePos, 2), value);
        _writePos += 2;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void WriteInt32(int value)
    {
        EnsureCapacity(4);
        BinaryPrimitives.WriteInt32LittleEndian(_buffer.AsSpan(_writePos, 4), value);
        _writePos += 4;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void WriteUInt32(uint value)
    {
        EnsureCapacity(4);
        BinaryPrimitives.WriteUInt32LittleEndian(_buffer.AsSpan(_writePos, 4), value);
        _writePos += 4;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void WriteInt64(long value)
    {
        EnsureCapacity(8);
        BinaryPrimitives.WriteInt64LittleEndian(_buffer.AsSpan(_writePos, 8), value);
        _writePos += 8;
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

        if (value.Length == 0)
        {
            WriteInt16(0);
            return;
        }

        int byteCount = Encoding.UTF8.GetByteCount(value);
        if (byteCount > short.MaxValue)
            throw new ArgumentException("String too long", nameof(value));

        EnsureCapacity(2 + byteCount);

        BinaryPrimitives.WriteInt16LittleEndian(_buffer.AsSpan(_writePos), (short)byteCount);
        _writePos += 2;

        Encoding.UTF8.GetBytes(value, _buffer.AsSpan(_writePos, byteCount));
        _writePos += byteCount;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void WriteBytes(ReadOnlySpan<byte> data)
    {
        EnsureCapacity(data.Length);
        data.CopyTo(_buffer.AsSpan(_writePos));
        _writePos += data.Length;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Span<byte> GetWritableSpan(int sizeHint = 0)
    {
        EnsureCapacity(sizeHint);
        return _buffer.AsSpan(_writePos);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Advance(int count)
    {
        if (count < 0 || _writePos + count > _buffer.Length)
            throw new ArgumentOutOfRangeException(nameof(count));
        _writePos += count;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private void EnsureAvailable(int required)
    {
        if (_readPos + required > _writePos)
            throw new InvalidOperationException("Not enough data in buffer");
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public byte ReadByte()
    {
        EnsureAvailable(1);
        return _buffer[_readPos++];
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public short ReadInt16()
    {
        EnsureAvailable(2);
        short v = BinaryPrimitives.ReadInt16LittleEndian(_buffer.AsSpan(_readPos, 2));
        _readPos += 2;
        return v;
    }

    public ushort ReadUInt16()
    {
        EnsureAvailable(2);
        ushort v = BinaryPrimitives.ReadUInt16LittleEndian(_buffer.AsSpan(_readPos, 2));
        _readPos += 2;
        return v;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public int ReadInt32()
    {
        EnsureAvailable(4);
        int v = BinaryPrimitives.ReadInt32LittleEndian(_buffer.AsSpan(_readPos, 4));
        _readPos += 4;
        return v;
    }

    public uint ReadUInt32()
    {
        EnsureAvailable(4);
        uint v = BinaryPrimitives.ReadUInt32LittleEndian(_buffer.AsSpan(_readPos, 4));
        _readPos += 4;
        return v;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public long ReadInt64()
    {
        EnsureAvailable(8);
        long v = BinaryPrimitives.ReadInt64LittleEndian(_buffer.AsSpan(_readPos, 8));
        _readPos += 8;
        return v;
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
        if (length == 0) return string.Empty;

        if (length < 0 || _readPos + length > _writePos)
            throw new InvalidDataException("Invalid string length");

        string str = Encoding.UTF8.GetString(_buffer, _readPos, length);
        _readPos += length;
        return str;
    }

    public byte[] ToArray() => WrittenSpan.ToArray();

    public int CopyTo(Span<byte> destination)
    {
        int count = Math.Min(destination.Length, _writePos);
        WrittenSpan.Slice(0, count).CopyTo(destination);
        return count;
    }

    public ReadOnlySpan<byte> ToSpan() => WrittenSpan;

    public int WritePosition
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => _writePos;
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        set => _writePos = value;
    }

    public int ReadPosition
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => _readPos;
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        set => _readPos = value;
    }

    public void SkipBytes(int count)
    {
        if (_readPos + count > _writePos)
            throw new InvalidOperationException("Not enough data");
        _readPos += count;
    }
}