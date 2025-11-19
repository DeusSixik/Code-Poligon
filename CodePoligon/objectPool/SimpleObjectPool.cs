using System.Runtime.CompilerServices;

namespace CodePoligon.objectPool;

public sealed class SimpleObjectPool<T> : IDisposable, IObjectPool<T> where T : class
{
    private readonly T[] _items;
    private readonly Func<T> _factory;
    private readonly Action<T>? _resetAction; // опциональный ресет состояния

    private int _head; // следующий свободный
    private int _tail; // следующий для возврата
    private int _count; // текущее количество в пуле

    private readonly object _sync = new();
    private bool _disposed;

    /// <summary>
    /// Создаёт пул с предельным размером.
    /// Объекты создаются лениво при первом запросе (zero startup cost).
    /// </summary>
    public SimpleObjectPool(Func<T> factory, int capacity = 512, Action<T>? resetAction = null)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(capacity);

        _items = new T[capacity];
        _factory = factory ?? throw new ArgumentNullException(nameof(factory));
        _resetAction = resetAction;
    }

    /// <summary>
    /// Берёт объект из пула или создаёт новый, если пул пуст.
    /// Потокобезопасно.
    /// </summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public T Allocate()
    {
        if (_count <= 0) return _factory();
        
        // Быстрый путь: есть свободные
        lock (_sync)
        {
            if (_count <= 0) return _factory();
            
            var item = _items[_head];
            _items[_head] = null!; // помогаем GC
            _head = (_head + 1) % _items.Length;
            _count--;
            return item;
        }

        // Пул пуст — создаём новый (не блокируя других)
        return _factory();
    }

    /// <summary>
    /// Возвращает объект в пул, если есть место.
    /// Если пул полон — объект отбрасывается (или можно выбросить исключение).
    /// </summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool Release(T item)
    {
        ArgumentNullException.ThrowIfNull(item);
        if (_disposed) return false;

        // Опционально сбрасываем состояние
        _resetAction?.Invoke(item);

        lock (_sync)
        {
            if (_count >= _items.Length)
                return false; // пул полон — объект уйдёт в GC

            _items[_tail] = item;
            _tail = (_tail + 1) % _items.Length;
            _count++;
            return true;
        }
    }

    public void Clear()
    {
        lock (_sync)
        {
            Array.Clear(_items, 0, _items.Length);
            _head = _tail = _count = 0;
        }
    }

    public int Count => Volatile.Read(ref _count);
    public int Capacity => _items.Length;

    public void Dispose()
    {
        if (_disposed) return;
        lock (_sync)
        {
            _disposed = true;
            Clear();
        }
    }
}