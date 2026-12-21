namespace IndicadorBluetooth.Helpers;

/// <summary>
/// Garante que só exista um app aberto.
/// Se abrirem de novo, a segunda cópia avisa a primeira para mostrar a janela e fecha.
/// </summary>
public sealed class SingleInstance : IDisposable
{
    private const string MutexName = @"Local\IndicadorBluetooth.Instance";
    private const string EventName = @"Local\IndicadorBluetooth.Show";

    private readonly Mutex _mutex;
    private readonly EventWaitHandle _showEvent;
    private bool _disposed;

    public SingleInstance()
    {
        _mutex = new Mutex(initiallyOwned: true, MutexName, out var createdNew);
        IsFirst = createdNew;
        _showEvent = new EventWaitHandle(false, EventResetMode.AutoReset, EventName);
    }

    public bool IsFirst { get; }

    /// <summary>Disparado (em outra thread) quando outra cópia pede para mostrar a janela.</summary>
    public event Action? ShowRequested;

    /// <summary>Usado pela primeira cópia: começa a escutar os pedidos.</summary>
    public void Listen()
    {
        var thread = new Thread(() =>
        {
            while (!_disposed)
            {
                _showEvent.WaitOne();
                if (!_disposed) ShowRequested?.Invoke();
            }
        })
        { IsBackground = true, Name = "SingleInstance" };
        thread.Start();
    }

    /// <summary>Usado pela segunda cópia: pede para a primeira aparecer.</summary>
    public void NotifyFirst() => _showEvent.Set();

    public void Dispose()
    {
        _disposed = true;
        if (IsFirst) _mutex.ReleaseMutex();
        _mutex.Dispose();
    }
}
