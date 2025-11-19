using System.Buffers;
using CodePoligon.serializers.byteBuffers;

namespace CodePoligon.serializers.binarry;

public class BinaryIo
{
    private const int BufferSize = 256 * 1024; // 256 КБ — оптимально для SSD (multiple of 4K)

    /// <summary>
    /// Записывает коллекцию объектов в файл.
    /// Каждый объект сериализуется через свой метод Write(IByteBuffer).
    /// </summary>
    public static void WriteAll<T>(string path, ReadOnlySpan<T> items) where T : IByteBufferWritable
    {
        // Арендуем большой буфер из пула — один на всю операцию
        byte[]? rented = null;
        Span<byte> buffer = rented = ArrayPool<byte>.Shared.Rent(BufferSize);

        try
        {
            using var fs = new FileStream(path, FileMode.Create, FileAccess.Write, FileShare.None,
                BufferSize, FileOptions.SequentialScan);

            using var byteBuffer = new DynamicByteBuffer(BufferSize, useArrayPool: true);

            foreach (ref readonly var item in items)
            {
                byteBuffer.ResetWrite();
                item.Write(byteBuffer);

                // Копируем только записанную часть в файловый буфер
                ReadOnlySpan<byte> data = byteBuffer.ToSpan();
                int pos = 0;

                while (pos < data.Length)
                {
                    int toCopy = Math.Min(BufferSize, data.Length - pos);
                    data.Slice(pos, toCopy).CopyTo(buffer);
                    fs.Write(buffer.Slice(0, toCopy));
                    pos += toCopy;
                }
            }
        }
        finally
        {
            if (rented != null)
                ArrayPool<byte>.Shared.Return(rented);
        }
    }

    /// <summary>
    /// Читает все объекты из файла.
    /// Каждый объект десериализуется через статический метод Read(IByteBuffer).
    /// </summary>
    public static T[] ReadAll<T>(string path) where T : IByteBufferReadable<T>
    {
        var list = new List<T>();
        byte[]? rented = null;
        Span<byte> fileBuffer = rented = ArrayPool<byte>.Shared.Rent(BufferSize);

        try
        {
            using var fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read,
                BufferSize, FileOptions.SequentialScan);

            using var byteBuffer = new DynamicByteBuffer(BufferSize, useArrayPool: true);

            int bytesRead;
            while ((bytesRead = fs.Read(fileBuffer)) > 0)
            {
                var chunk = fileBuffer.Slice(0, bytesRead);

                // Подаём чанк в буфер для чтения
                byteBuffer.WriteBytes(chunk); // кастомный метод или CopyFrom

                byteBuffer.ResetRead();

                while (byteBuffer.BytesAvailable > 0)
                {
                    T item = T.Read(byteBuffer);
                    list.Add(item);
                }
            }
        }
        finally
        {
            if (rented != null)
                ArrayPool<byte>.Shared.Return(rented);
        }

        return list.ToArray();
    }
}