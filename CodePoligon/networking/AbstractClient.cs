using CodePoligon.networking.connection;
using Unigine;

namespace CodePoligon.networking;

public abstract class AbstractClient : IDisposable
{
    public static AbstractClient? Instance { get; private set; }

    public volatile bool IsRunning;
    public Thread? ClientThread { get; protected set; }

    public IConnectionClient? Client { get; protected set; }

    /// <summary>
    /// Токен отмены для клиентского цикла.
    /// </summary>
    protected CancellationTokenSource? CancellationSource { get; private set; }

    protected AbstractClient(Thread clientThread)
    {
        ClientThread = clientThread;
    }

    /// <summary>
    /// Подключение к серверу. Должно инициировать сетевое соединение, но не обязательно запускать цикл.
    /// </summary>
    public abstract Task<bool> Connect(string host = "127.0.0.1", ushort port = 21893);

    /// <summary>
    /// Запуск клиентского цикла в отдельном потоке.
    /// </summary>
    public virtual void StartClient()
    {
        if (IsRunning)
            return;

        SetInstance();
        CancellationSource = new CancellationTokenSource();
        IsRunning = true;

        ClientThread = new Thread(() => ClientLoop(CancellationSource.Token))
        {
            Name = "Client Thread",
            IsBackground = true
        };

        ClientThread.Start();
    }

    /// <summary>
    /// Основной цикл клиента. Должен регулярно опрашивать сетевую библиотеку.
    /// </summary>
    protected abstract void ClientLoop(CancellationToken token);

    /// <summary>
    /// Корректное завершение работы клиента (без IDisposable).
    /// </summary>
    public virtual void StopClient()
    {
        if (!IsRunning)
            return;

        IsRunning = false;
        CancellationSource?.Cancel();
    }

    /// <summary>
    /// Разрыв соединения (логический disconnect, без остановки цикла).
    /// </summary>
    public abstract void Disconnect();

    protected virtual void OnBeforeDispose() { }

    public virtual void Dispose()
    {
        OnBeforeDispose();

        // Запрашиваем остановку цикла
        StopClient();

        // Даём потоку время завершиться, но не вешаем игру навсегда
        if (ClientThread != null && ClientThread.IsAlive)
        {
            try
            {
                if (!ClientThread.Join(2000))
                {
                    Log.WarningLine("Client Thread can't stop!");
                }
            }
            catch
            {
                // ignored
            }
        }

        Disconnect();
        CancellationSource?.Dispose();
        ClearInstance();
        GC.SuppressFinalize(this);
    }

    protected void SetInstance() => Instance = this;

    protected static void ClearInstance() => Instance = null;
}