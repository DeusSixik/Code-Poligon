using System.Runtime.CompilerServices;
using CodePoligon.serializers.byteBuffers;
using Unigine;

namespace CodePoligon.networking.packets;

public delegate BaseNetworkPacket PacketFactory(IByteBuffer buffer);

public static class PacketRegistry
{
    private static readonly Dictionary<Type, ushort> Ids = new(256);
    private static readonly Dictionary<ushort, PacketFactory> S2C = new(128);
    private static readonly Dictionary<ushort, PacketFactory> C2S = new(128);

    private static readonly object Lock = new();
    private static ushort _packetId = 1;
    
    public static void RegisterS2C<T>() where T : BaseS2CPacket, new()
    {
        RegisterS2C<T>(_packetId++);
    }
    
    public static void RegisterS2C<T>(ushort packetId) where T : BaseS2CPacket, new()
    {
        Register(S2C, packetId, buffer => new T { Buffer = buffer }, typeof(T)); 
    }

    public static void RegisterC2S<T>() where T : BaseC2SPacket, new()
    {
        RegisterC2S<T>(_packetId++);
    }
    
    public static void RegisterC2S<T>(ushort packetId) where T : BaseC2SPacket, new()
    {
        Register(C2S, packetId, buffer => new T { Buffer = buffer }, typeof(T));
    }

    private static void Register(Dictionary<ushort, PacketFactory> registry, ushort id, PacketFactory factory, Type type)
    {
        lock (Lock)
        {
            if (registry.ContainsKey(id))
                throw new InvalidOperationException($"Packet ID {id} already registered");

            registry[id] = factory;
            Ids[type] = id;
            Log.MessageLine($"[Register]: New network packet with ID {id}");
        }
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static BaseNetworkPacket? CreateS2C(ushort id, IByteBuffer buffer)
        => S2C.TryGetValue(id, out var factory) ? factory(buffer) : null;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static BaseNetworkPacket? CreateC2S(ushort id, IByteBuffer buffer)
        => C2S.TryGetValue(id, out var factory) ? factory(buffer) : null;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static ushort GetPacketId(Type type) => Ids.TryGetValue(type, out var id) ? id : throw new InvalidOperationException();
    
    public static void Clear()
    {
        lock (Lock)
        {
            S2C.Clear();
            C2S.Clear();
        }
    }
}

