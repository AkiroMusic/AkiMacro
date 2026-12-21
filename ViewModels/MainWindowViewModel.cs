using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Input;
using CommunityToolkit.Mvvm.Input;
using AkiMacro.Input;
using AkiMacro.MacroEngine;

namespace AkiMacro.ViewModels;

public class MainWindowViewModel : INotifyPropertyChanged
{
    private readonly MacroCoordinator _coordinator;
    private readonly SynchronizationContext? _syncContext;
    private bool _isRunning;
    private string _errorMessage = "";

    public event PropertyChangedEventHandler? PropertyChanged;

    public bool IsRunning
    {
        get => _isRunning;
        set
        {
            if (_isRunning == value) return;
            _isRunning = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(StatusText));
        }
    }

    public string StatusText => IsRunning ? "运行中" : "已停止";

    public string ErrorMessage
    {
        get => _errorMessage;
        set
        {
            _errorMessage = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(ShowError));
        }
    }

    public bool ShowError => !string.IsNullOrEmpty(ErrorMessage);

    public ICommand ToggleCommand { get; }
    public ICommand DismissErrorCommand { get; }

    public MainWindowViewModel()
        : this(null, null)
    {
    }

    public MainWindowViewModel(IInputSimulator? inputSim, IButtonStateProvider? buttonState)
    {
        inputSim ??= new Win32InputSimulator();
        buttonState ??= new Win32ButtonStateProvider();
        _syncContext = SynchronizationContext.Current;
        _coordinator = new MacroCoordinator(inputSim, buttonState);
        _coordinator.OnWorkerError += OnWorkerError;
        ToggleCommand = new RelayCommand(Toggle);
        DismissErrorCommand = new RelayCommand(() => ErrorMessage = "");
    }

    private void OnWorkerError(string message)
    {
        if (_syncContext != null)
            _syncContext.Post(_ => ApplyWorkerError(message), null);
        else
            ApplyWorkerError(message);
    }

    private void ApplyWorkerError(string message)
    {
        ErrorMessage = message;
        IsRunning = false;
    }

    public void Toggle()
    {
        if (IsRunning)
        {
            _coordinator.StopAll();
            IsRunning = false;
            return;
        }

        ErrorMessage = "";
        _coordinator.StartAll();
        IsRunning = _coordinator.AnyRunning;
    }

    public void Shutdown()
    {
        _coordinator.OnWorkerError -= OnWorkerError;
        _coordinator.StopAll();
        IsRunning = false;
    }

    protected void OnPropertyChanged([CallerMemberName] string? name = null)
        => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}
