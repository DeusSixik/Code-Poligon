using System.Buffers;
using System.Buffers.Binary;
using System.Runtime.CompilerServices;
using System.Text;

namespace CodePoligon.serializers.byteBuffers;

public sealed class FileByteBuffer : IByteBuffer, IDisposable
{
    private const int DefaultCapacity = 65_536; 
    private const int MaxPooledSize = 1 * 1024 * 1024; 

    private byte[] _buffer;
    private int _writePosition;
    private int _readPosition;
    private readonly bool _isPooled;
    private bool _disposed;
    
    private FileStream? _fileStream;
    private readonly string? _filePath;
    private readonly FileMode _fileMode;
    
    public FileByteBuffer(int capacity = DefaultCapacity)
    {
        _buffer = RentBuffer(capacity);
        _isPooled = true;
    }

    public FileByteBuffer(string filePath, FileMode mode = FileMode.OpenOrCreate)
    {
        _filePath = filePath ?? throw new ArgumentNullException(nameof(filePath));
        _fileMode = mode;
        _buffer = RentBuffer(DefaultCapacity);
        _isPooled = true;

        OpenFileStream();
        if (mode == FileMode.Open && _fileStream!.Length > 0)
        {
            LoadFromFile();
        }
    }

    private void OpenFileStream()
    {
        _fileStream = new FileStream(_filePath!, _fileMode, 
            _fileMode == FileMode.Open ? FileAccess.Read : FileAccess.ReadWrite,
            FileShare.None, DefaultCapacity, FileOptions.SequentialScan);
    }

    private void LoadFromFile()
    {
        long length = _fileStream!.Length;
        if (length > int.MaxValue) throw new NotSupportedException("File too large");

        EnsureCapacity((int)length);
        int read = _fileStream.Read(_buffer, 0, (int)length);
        _writePosition = read;
    }

    private byte[] RentBuffer(int minCapacity)
    {
        if (minCapacity <= MaxPooledSize)
            return ArrayPool<byte>.Shared.Rent(Math.Max(minCapacity, DefaultCapacity));

        return new byte[minCapacity];
    }

    private void EnsureCapacity(int required)
    {
        if (required <= _buffer.Length) return;

        int newCapacity = Math.Max(_buffer.Length * 2, required);
        newCapacity = Math.Max(newCapacity, DefaultCapacity);

        var newBuffer = RentBuffer(newCapacity);
        Buffer.BlockCopy(_buffer, 0, newBuffer, 0, _writePosition);

        ReturnBuffer(_buffer);
        _buffer = newBuffer;
    }

    private void ReturnBuffer(byte[] buffer)
    {
        if (_isPooled && buffer.Length <= MaxPooledSize)
            ArrayPool<byte>.Shared.Return(buffer);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void WriteByte(byte value)
    {
        EnsureCapacity(_writePosition + 1);
        _buffer[_writePosition++] = value;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void WriteInt16(short value)
    {
        EnsureCapacity(_writePosition + 2);
        BinaryPrimitives.WriteInt16LittleEndian(_buffer.AsSpan(_writePosition, 2), value);
        _writePosition += 2;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void WriteUInt16(ushort value)
    {
        EnsureCapacity(_writePosition + 2);
        BinaryPrimitives.WriteUInt16LittleEndian(_buffer.AsSpan(_writePosition, 2), value);
        _writePosition += 2;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void WriteInt32(int value)
    {
        EnsureCapacity(_writePosition + 4);
        BinaryPrimitives.WriteInt32LittleEndian(_buffer.AsSpan(_writePosition, 4), value);
        _writePosition += 4;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void WriteUInt32(uint value)
    {
        EnsureCapacity(_writePosition + 4);
        BinaryPrimitives.WriteUInt32LittleEndian(_buffer.AsSpan(_writePosition, 4), value);
        _writePosition += 4;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void WriteInt64(long value)
    {
        EnsureCapacity(_writePosition + 8);
        BinaryPrimitives.WriteInt64LittleEndian(_buffer.AsSpan(_writePosition, 8), value);
        _writePosition += 8;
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
        EnsureCapacity(_writePosition + 2 + maxBytes);

        int byteCount = Encoding.UTF8.GetBytes(value, _buffer.AsSpan(_writePosition + 2));
        WriteInt16((short)byteCount);
        _writePosition += byteCount;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public byte ReadByte()
    {
        if (_readPosition >= _writePosition) throw new EndOfStreamException();
        return _buffer[_readPosition++];
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public short ReadInt16()
    {
        if (_readPosition + 2 > _writePosition) throw new EndOfStreamException();
        short value = BinaryPrimitives.ReadInt16LittleEndian(_buffer.AsSpan(_readPosition, 2));
        _readPosition += 2;
        return value;
    }

    public ushort ReadUInt16()
    {
        if (_readPosition + 2 > _writePosition) throw new EndOfStreamException();
        ushort value = BinaryPrimitives.ReadUInt16LittleEndian(_buffer.AsSpan(_readPosition, 2));
        _readPosition += 2;
        return value;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public int ReadInt32()
    {
        if (_readPosition + 4 > _writePosition) throw new EndOfStreamException();
        int value = BinaryPrimitives.ReadInt32LittleEndian(_buffer.AsSpan(_readPosition, 4));
        _readPosition += 4;
        return value;
    }

    public uint ReadUInt32()
    {
        if (_readPosition + 4 > _writePosition) throw new EndOfStreamException();
        uint value = BinaryPrimitives.ReadUInt32LittleEndian(_buffer.AsSpan(_readPosition, 4));
        _readPosition += 4;
        return value;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public long ReadInt64()
    {
        if (_readPosition + 8 > _writePosition) throw new EndOfStreamException();
        long value = BinaryPrimitives.ReadInt64LittleEndian(_buffer.AsSpan(_readPosition, 8));
        _readPosition += 8;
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

        if (length < 0 || _readPosition + length > _writePosition)
            throw new InvalidDataException("Invalid string length");

        string str = Encoding.UTF8.GetString(_buffer, _readPosition, length);
        _readPosition += length;
        return str;
    }

    public int CopyTo(Span<byte> destination)
    {
        int count = Math.Min(destination.Length, _writePosition);
        _buffer.AsSpan(0, count).CopyTo(destination);
        return count;
    }

    public byte[] ToArray() => ToSpan().ToArray();

    public ReadOnlySpan<byte> ToSpan() => _buffer.AsSpan(0, _writePosition);


    public void FlushToFile()
    {
        if (_fileStream == null || !_fileStream.CanWrite) return;

        _fileStream.Seek(0, SeekOrigin.Begin);
        _fileStream.Write(_buffer, 0, _writePosition);
        _fileStream.Flush();
        _fileStream.SetLength(_writePosition);
    }

    public void Reset()
    {
        _writePosition = 0;
        _readPosition = 0;
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;

        FlushToFile();
        _fileStream?.Dispose();

        if (_isPooled)
            ReturnBuffer(_buffer);
    }
}