using System.Diagnostics;
using CodePoligon.serializers.binarry;
using CodePoligon.serializers.byteBuffers;

namespace CodePoligon;

public class SerializerTest
{
    public static void Init()
    {
        Test[] tests = new Test[5000];
        for (var i = 0; i < tests.Length; i++)
        {
            Random random = new Random();
            tests[i] = new Test(Guid.NewGuid().ToString(), random.Next(), random.Next(), random.Next());
        }
        
        Console.WriteLine("Запись");
        Stopwatch stopwatch = Stopwatch.StartNew();
        BinaryIo.WriteAll("test.binarry", new ReadOnlySpan<IByteBufferWritable>(tests));
        stopwatch.Stop();
        Console.WriteLine($"Время выполнения: {stopwatch.ElapsedMilliseconds} мс");
        Console.WriteLine($"Время выполнения: {stopwatch.Elapsed.TotalMilliseconds} мс");
        
        Console.WriteLine("Чтение");
        stopwatch.Restart();
        Test[] t = BinaryIo.ReadAll<Test>("test.binarry");
        stopwatch.Stop();
        Console.WriteLine($"Время выполнения: {stopwatch.ElapsedMilliseconds} мс");
        Console.WriteLine($"Время выполнения: {stopwatch.Elapsed.TotalMilliseconds} мс");
    }
    
    [Serializable]
    public class Test : IByteBufferWritable, IByteBufferReadable<Test>
    {
        
        public String value;
        public int i1;
        public int i2;
        public int i3;

        public Test(String value,  int i1, int i2, int i3)
        {
            this.value = value;
            this.i1 = i1;
            this.i2 = i2;
            this.i3 = i3;
        }
        
        public void Write(IByteBuffer buffer)
        {
            buffer.WriteString(value);
            buffer.WriteInt32(i1);
            buffer.WriteInt32(i2);
            buffer.WriteInt32(i3);
        }

        public static Test Read(IByteBuffer buffer)
        {
            return new Test(buffer.ReadString(),  buffer.ReadInt32(), buffer.ReadInt32(), buffer.ReadInt32());
        }
    }
}