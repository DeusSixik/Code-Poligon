using System.Diagnostics;
using System.Numerics;
using System.Text;
using CodePoligon.serializers.byteBuffers;

namespace CodePoligon;

public class PacketSenderSimulatorTest
{
    public static readonly Random Random = new Random(512);
    public static readonly List<Packet> NetworkData = new List<Packet>();
    public static readonly Dictionary<Guid, Entity> Entities = new();
    
    public static readonly Queue<IByteBuffer> SendedPackets = new();
    
    public static StringBuilder Start()
    {
        int maxTicks = 1000;

        int entitiesCount = 1000;

        for (int i = 0; i < entitiesCount; i++)
            new Entity(Guid.NewGuid().ToString());
        
        StringBuilder data = new StringBuilder();

        Stopwatch stopwatch = Stopwatch.StartNew();
        
        int f = 0;
        while (true)
        {
            Stopwatch tickTime = Stopwatch.StartNew();

            try
            {
                if (f % 50 == 0)
                {
                    Console.Clear();
                    Console.WriteLine($"TickCount :{f}");
                }

                if (f >= maxTicks) break;
                
                foreach (var value in Entities.Values)
                    value.Tick(f);

                ProcessPackets();
                f++;
            }
            finally
            {
                tickTime.Stop();

                if (f % 20 == 0)
                    Console.WriteLine($"Tick :{tickTime.ElapsedMilliseconds}ms");
            }
        }
        
        stopwatch.Stop();

        data.AppendLine($"Время выполнения: {stopwatch.ElapsedMilliseconds} мс");
        data.AppendLine($"Время выполнения: {stopwatch.Elapsed.TotalMilliseconds} мс");
        data.AppendLine($"Время выполнения: {stopwatch.ElapsedTicks} тиков");
        
        return data;
    }

    static void ProcessPackets()
    {
        if(!NetworkData.Any()) return;
        
        foreach (Packet packet in NetworkData)
        {
            DynamicByteBuffer buffer = ByteBufferPools.Concurrent.Rent();
            packet.Write(buffer);
            SendedPackets.Enqueue(buffer);
            ByteBufferPools.Concurrent.Return(buffer);
        }
    }
    
    public class Entity
    {
        public string Name { get; set; }
        public Vector3 Position { get; set; }
        public Quaternion Rotation { get; set; }
        public Guid guid {get; set;}

        public int tickUpdate;

        public Entity(string name)
        {
            this.Name = name;
            this.Position = Vector3.Zero;
            this.Rotation = Quaternion.Identity;
            this.guid = Guid.NewGuid();
            
            tickUpdate = Random.Next(1, 5);
            
            Entities.Add(guid, this);
        }

        public void FromPacket(Packet packet)
        {
            this.Name = packet.Name;
            this.Position = packet.Position;
            this.Rotation = packet.Rotation;
        }

        public void Tick(int tick)
        {
            if (tick % tickUpdate == 0)
            {
                this.Position += Vector3.One;
                this.Position += new Vector3(Random.Next(), 0, Random.Next());
                this.Rotation *= Quaternion.CreateFromAxisAngle(Vector3.UnitX, Random.Next());
                NetworkData.Add(new Packet(Name, Position, Rotation, guid));
            }
        }
    }
    
    public class Packet
    {

        public readonly string Name;
        public readonly Vector3 Position;
        public readonly Quaternion Rotation;
        public readonly Guid Guid;
        
        public Packet(string name, Vector3 position, Quaternion rotation, Guid entityId)
        {
            this.Name = name;
            this.Position = position;
            this.Rotation = rotation;
            this.Guid = entityId;
        }

        public void Write(IByteBuffer buffer)
        {
            buffer.WriteString(Name);
            buffer.WriteSingle(Position.X);
            buffer.WriteSingle(Position.Y);
            buffer.WriteSingle(Position.Z);
            buffer.WriteSingle(Rotation.X);
            buffer.WriteSingle(Rotation.Y);
            buffer.WriteSingle(Rotation.Z);
            buffer.WriteSingle(Rotation.W);
            buffer.WriteString(Guid.ToString());
        }

        public static Packet Read(IByteBuffer buffer)
        {
            return new Packet(buffer.ReadString(), 
                new Vector3(buffer.ReadSingle(), buffer.ReadSingle(), buffer.ReadSingle()),
                new Quaternion(buffer.ReadSingle(), buffer.ReadSingle(), buffer.ReadSingle(), buffer.ReadSingle()),
                Guid.Parse(buffer.ReadString())
            );
        }
    }
}