namespace CodePoligon.serializers.byteBuffers;

public interface IByteBufferReadable<out T>
{
    static abstract T Read(IByteBuffer buffer);
}