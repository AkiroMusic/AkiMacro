using AkiMacro.Input;

namespace AkiMacro.MacroEngine;

public abstract class MacroWorkerBase
{
    public event Action<string>? OnError;

    private CancellationTokenSource? _cts;
    private readonly object _stateLock = new();
    protected Thread? _thread;
    protected volatile bool _running;

    public bool IsRunning => _running;
    public string? LastError { get; protected set; }

    public void Start(IButtonStateProvider buttonState, IInputSimulator inputSim)
    {
        lock (_stateLock)
        {
            if (_running) return;
            if (_thread is { IsAlive: true }) return;
            LastError = null;
            var cts = new CancellationTokenSource();
            _cts = cts;
            var token = cts.Token;
            _running = true;
            var thread = new Thread(() => RunCore(buttonState, inputSim, token, cts))
            {
                IsBackground = true,
                Name = GetType().Name
            };
            _thread = thread;
            try
            {
                thread.Start();
            }
            catch
            {
                _running = false;
                _thread = null;
                if (ReferenceEquals(_cts, cts)) _cts = null;
                cts.Dispose();
                throw;
            }
        }
    }

    private void RunCore(IButtonStateProvider buttonState, IInputSimulator inputSim, CancellationToken token, CancellationTokenSource cts)
    {
        try
        {
            Run(buttonState, inputSim, token);
        }
        catch (Exception ex)
        {
            ReportError($"宏运行异常：{ex.Message}");
        }
        finally
        {
            lock (_stateLock)
            {
                if (ReferenceEquals(_thread, Thread.CurrentThread))
                {
                    _running = false;
                    _thread = null;
                }
                if (ReferenceEquals(_cts, cts))
                    _cts = null;
            }
            cts.Dispose();
        }
    }

    protected void ReportError(string message)
    {
        LastError = message;
        lock (_stateLock)
        {
            if (ReferenceEquals(_thread, Thread.CurrentThread))
                _running = false;
        }
        OnError?.Invoke(message);
    }

    public void Stop()
    {
        Thread? thread;
        CancellationTokenSource? cts;
        lock (_stateLock)
        {
            thread = _thread;
            cts = _cts;
            if (ReferenceEquals(thread, Thread.CurrentThread))
            {
                _thread = null;
                thread = null;
            }
            _running = false;
        }

        try
        {
            cts?.Cancel();
        }
        catch (ObjectDisposedException)
        {
        }

        if (thread != null)
        {
            var joined = thread.Join(TimeSpan.FromSeconds(2));
            if (joined)
            {
                CancellationTokenSource? ctsToDispose = null;
                lock (_stateLock)
                {
                    if (ReferenceEquals(_thread, thread))
                        _thread = null;
                    if (ReferenceEquals(_cts, cts))
                    {
                        _cts = null;
                        ctsToDispose = cts;
                    }
                }
                try
                {
                    ctsToDispose?.Dispose();
                }
                catch (ObjectDisposedException)
                {
                }
            }
        }
    }

    protected abstract void Run(IButtonStateProvider buttonState, IInputSimulator inputSim, CancellationToken token);
}
