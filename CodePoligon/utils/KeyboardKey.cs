namespace CodePoligon.utils;

public class KeyboardKey
{
    public ConsoleKey Key { get; protected set; }
    public Action Action { get; protected set; }

    public KeyboardKey(ConsoleKey key, Action action)
    {
        this.Key = key;
        this.Action = action;
        KeyManager.Put(this);
    }

    public void TryExecute() => Action();
}

public class KeyManager
{
    protected static Dictionary<ConsoleKey, List<KeyboardKey>> _keys = new Dictionary<ConsoleKey, List<KeyboardKey>>();

    public static void Put(KeyboardKey key)
    {
        List<KeyboardKey> find = _keys.GetValueOrDefault(key.Key, new List<KeyboardKey>());
        find.Add(key);
        _keys[key.Key] = find;
    }

    public static bool Execute(ConsoleKeyInfo keyInfo)
    {
        var find = _keys.GetValueOrDefault(keyInfo.Key, new List<KeyboardKey>());
        if (!find.Any()) return false;
        foreach (var keyboardKey in find)
            keyboardKey.TryExecute();
        return true;
    }
}