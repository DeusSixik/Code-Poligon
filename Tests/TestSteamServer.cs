using Steamworks;

namespace Tests;

public class TestSteamServer
{
    public static void Init()
    {
        var server = new SteamServerInit("endless_cycle", "Endless Cycle")
        {
            GamePort = 28015,
            Secure = true,
            QueryPort = 28016
        };

        try
        {
            SteamServer.Init(4000, server);
        }
        catch (Exception e)
        {
            Console.WriteLine(e);
        }
    }
}