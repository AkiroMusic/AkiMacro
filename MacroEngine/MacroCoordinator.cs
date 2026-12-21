using AkiMacro.Input;

namespace AkiMacro.MacroEngine;

public class MacroCoordinator
{
    public event Action<string>? OnWorkerError;

    private readonly RotationWorker _rotation = new();
    private readonly DoubleClickWorker _doubleClick = new();
    private readonly IInputSimulator _inputSim;
    private readonly IButtonStateProvider _buttonState;
    private readonly object _gate = new();
    private bool _started;
    private int _generation;

    public MacroCoordinator(IInputSimulator inputSim, IButtonStateProvider buttonState)
    {
        _inputSim = inputSim;
        _buttonState = buttonState;
        _rotation.OnError += HandleWorkerError;
        _doubleClick.OnError += HandleWorkerError;
    }

    public bool IsRotationRunning => _rotation.IsRunning;
    public bool IsDoubleClickRunning => _doubleClick.IsRunning;
    public bool AnyRunning => _rotation.IsRunning || _doubleClick.IsRunning;

    public void StartAll()
    {
        string? startError = null;
        lock (_gate)
        {
            if (_started) return;
            _generation++;
            _started = true;
            try
            {
                _rotation.Start(_buttonState, _inputSim);
                _doubleClick.Start(_buttonState, _inputSim);
            }
            catch (Exception ex)
            {
                _started = false;
                _rotation.Stop();
                _doubleClick.Stop();
                startError = $"宏启动失败：{ex.Message}";
            }
        }
        if (startError != null) OnWorkerError?.Invoke(startError);
    }

    public void StopAll()
    {
        lock (_gate)
        {
            if (!_started) return;
            _started = false;
            _rotation.Stop();
            _doubleClick.Stop();
        }
    }

    private void HandleWorkerError(string message)
    {
        int gen = Volatile.Read(ref _generation);
        ThreadPool.QueueUserWorkItem(_ =>
        {
            bool active;
            lock (_gate)
            {
                active = _started && gen == _generation;
                if (active)
                {
                    _started = false;
                    _rotation.Stop();
                    _doubleClick.Stop();
                }
            }
            if (active)
                OnWorkerError?.Invoke(message);
        });
    }
}
