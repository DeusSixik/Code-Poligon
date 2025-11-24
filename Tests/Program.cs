using CodePoligon;
using CodePoligon.networking;
using CodePoligon.utils;
using Steamworks;

namespace Tests;

class Program
{
    static DedicatedServer? server;
    static BasicGameClient? client;

    static void Main(string[] args)
    {
        // PacketTests.Init();
        // ServerTest();
        TestSteamServer.Init();
    }

    static void ServerTest()
    {
        try
        {
            // Для локального теста лучше использовать разные AppId или хотя бы steam_appid.txt
            SteamClient.Init(480); // Spacewar
            
            server = new BasicGameServer(21893);
            server.StartServer();

            Console.WriteLine("Server started, starting client in 1 sec...");
            Thread.Sleep(1000);

            client = new BasicGameClient();
            client.StartClient();
            client.Connect("127.0.0.1", 21893);
            
            Keys();
            InputKey();

            client?.Dispose();
            server?.Dispose();

            SteamClient.Shutdown();
        }
        catch (Exception ex)
        {
            Console.WriteLine(ex);
        }
    }

    static void InputKey()
    {
        if (KeyManager.Execute(Console.ReadKey()))
            InputKey();
    }

    static void Keys()
    {
        new KeyboardKey(ConsoleKey.I, () =>
        {
            new TestPacketS2C("Fobos", 2004).SendTo(server.GetPlayers().First());
        });
    }
}