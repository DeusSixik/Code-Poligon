# Code Poligon
Library for CSharp. It is intended primarily for the integration of different systems into Unigine.
The library itself has add-ons on different libraries for easier interaction between them.

## Functions
- ByteBuffer (The main tool for serialization and deserialization. The whole network is based on it)
- Server/Client Abstraction (It makes it much easier to integrate Network Frameworks. We use Facepunch Steamworks and Photon)
- ObjectPools (A simple pool of objects. We use it to minimize the load on the GC Buffer.)


## Examples
### Server
```csharp
//Steam Works

SteamClient.Init(480); // 480 is a game Id

GameServer server = new GameServer(21893); // 21893 is a port;
server.StartServer();

// When server need stop

server.Dispose();
// Or
server.StopServer();
```

### Client
```csharp
//Steam Works

SteamClient.Init(480); // 480 is a game Id

GameClient client = new GameClient();
client.StartClient();

//Optional for connection to server
client.Connect("127.0.0.1", 21893); // Server ip and port

// When client not needed
client.Dispose();

//When need disconnect from server
client.Disconnect();
```

### Packets

Create packet
```csharp
//Packet from Server to Client
public class MyPacketS2C : BaseS2CPacket
{
    private string name;
    private int pos;
    
    public MyClientPacket() { }
    
    public MyClientPacket(string name, int pos)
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
```
Register Packet
```csharp

//To Client
PacketRegistry.RegisterS2C<MyClientPacket>();

//To Server
PacketRegistry.RegisterS2C<MyServerPacket>();
```

Send packet
```csharp
//To Player
IConnectionClient player = ...
new MyClientPacket("Fobos", 2004).SendTo(player);

//To All Server
DedicatedServer server = ...
new MyClientPacket("Fobos", 2004).SendAll(server);

//To Server
new MyServerPacket("Hello world").SendToServer();
```