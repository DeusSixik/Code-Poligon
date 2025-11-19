using System.Collections.Concurrent;
using System.Runtime.CompilerServices;
using CodePoligon.objectPool;

namespace CodePoligon.serializers.byteBuffers;

public class ByteBufferPools
{
    public static class Lock
    {
        private static readonly SimpleObjectPool<DynamicByteBuffer> Pool = new(
            factory: () => new DynamicByteBuffer(initialCapacity: 1024, useArrayPool: true),
            capacity: 1024,
            resetAction: buffer => buffer.Clear()
        );

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static DynamicByteBuffer Rent() => Pool.Allocate();

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static void Return(DynamicByteBuffer buffer) => Pool.Release(buffer);
    }
    
    public static class Concurrent
    {
        private static readonly ConcurrentQueue<DynamicByteBuffer> Queue = new();

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static DynamicByteBuffer Rent()
        {
            return Queue.TryDequeue(out var buffer) ? buffer : new DynamicByteBuffer(1024, useArrayPool: true);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static void Return(DynamicByteBuffer buffer)
        {
            if (buffer.Capacity > 8192) return; 
            buffer.Clear();
            Queue.Enqueue(buffer);
        }
    }
}