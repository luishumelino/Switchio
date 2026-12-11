using Switchio.Windows.Interop;

namespace Switchio.Windows.Services;

/// <summary>
/// Ensures only one Switchio instance runs per user session and signals the primary instance to restore its window.
/// </summary>
public sealed class SingleInstanceGuard : IDisposable
{
    private const string MutexName = @"Local\Switchio_SingleInstance_Mutex_v1";
    private const string ActivationEventName = @"Local\Switchio_Activate_Event_v1";

    private readonly Mutex _mutex;
    private readonly EventWaitHandle _activationEvent;
    private readonly CancellationTokenSource _cts = new();
    private readonly Thread? _listenerThread;
    private bool _disposed;

    public SingleInstanceGuard()
    {
        _mutex = new Mutex(initiallyOwned: true, name: MutexName, createdNew: out bool createdNew);
        _activationEvent = new EventWaitHandle(
            initialState: false,
            mode: EventResetMode.AutoReset,
            name: ActivationEventName);

        IsPrimaryInstance = createdNew;

        if (IsPrimaryInstance)
        {
            _listenerThread = new Thread(ListenForActivations)
            {
                IsBackground = true,
                Name = "Switchio.SingleInstanceListener"
            };
            _listenerThread.Start();
        }
    }

    public bool IsPrimaryInstance { get; }

    public event EventHandler? ActivationRequested;

    public void SignalPrimaryInstance()
    {
        try
        {
            _activationEvent.Set();
        }
        catch
        {
            // Ignore signaling errors if the primary instance is shutting down.
        }
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        _cts.Cancel();

        if (_listenerThread is { IsAlive: true })
        {
            _listenerThread.Join(TimeSpan.FromMilliseconds(500));
        }

        if (IsPrimaryInstance)
        {
            try
            {
                _mutex.ReleaseMutex();
            }
            catch
            {
                // Ignore if already released.
            }
        }

        _cts.Dispose();
        _activationEvent.Dispose();
        _mutex.Dispose();
    }

    private void ListenForActivations()
    {
        WaitHandle[] handles = [_activationEvent, _cts.Token.WaitHandle];

        while (!_cts.IsCancellationRequested)
        {
            int signaledIndex = WaitHandle.WaitAny(handles);
            if (signaledIndex == 0 && !_disposed)
            {
                ActivationRequested?.Invoke(this, EventArgs.Empty);
            }
            else
            {
                break;
            }
        }
    }
}
