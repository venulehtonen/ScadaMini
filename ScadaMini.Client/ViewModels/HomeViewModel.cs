using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ScadaMini.Client.Models;
using ScadaMini.Client.Services;

namespace ScadaMini.Client.ViewModels;

public partial class HomeViewModel : ObservableObject
{
    private readonly IDeviceApi _api;
    private readonly SemaphoreSlim _speedWrites = new(1);
    private CancellationTokenSource? _pendingSpeed;
    private CancellationToken _lifetime;

    public HomeViewModel(IDeviceApi api)
    {
        _api = api;
    }

    public string Title => "Home";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(FanState), nameof(Temperature), nameof(LastReading))]
    private DeviceStatus? _status;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ConnectionStatus))]
    private bool _isConnected;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ConnectionStatus))]
    private string? _error;

    private int _fanSpeed;
    public int FanSpeed
    {
        get => _fanSpeed;
        set
        {
            if (!SetProperty(ref _fanSpeed, value)) return;

            _pendingSpeed?.Cancel();
            var pending = CancellationTokenSource.CreateLinkedTokenSource(_lifetime);
            _pendingSpeed = pending;
            _ = WriteSpeedAsync(value, pending);
        }
    }

    public string ConnectionStatus => IsConnected ? "Ansluten" :
        Error is null ? "Ansluter…" : "Frånkopplad";
    public string FanState => Status is null ? "—" : Status.LampOn ? "På" : "Av";
    public string Temperature => Status is null ? "—" : $"{Status.CurrentTemp:F1} °C";
    public string LastReading => Status is null ? "—" : $"{Status.LastUpdated.ToLocalTime():HH:mm:ss}";

    // Start from the UI thread so binding notifications use its synchronization context.
    public async Task WatchAsync(CancellationToken cancellationToken)
    {
        _lifetime = cancellationToken;
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(1));
        try
        {
            do
            {
                await ExecuteRequestAsync(async () => ApplyStatus(await _api.GetStatusAsync(cancellationToken)));
            }
            while (await timer.WaitForNextTickAsync(cancellationToken));
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
        }
    }

    [RelayCommand]
    private async Task ToggleLampAsync()
    {
        if (IsConnected && Status is { } status)
            await ExecuteRequestAsync(() => _api.SetLampAsync(!status.LampOn, _lifetime));
    }

    private void ApplyStatus(DeviceStatus status)
    {
        Status = status;
        if (_pendingSpeed is null && _speedWrites.CurrentCount != 0)
            SetProperty(ref _fanSpeed, status.FanSpeed, nameof(FanSpeed));

        IsConnected = true;
        Error = null;
    }

    private async Task WriteSpeedAsync(int speed, CancellationTokenSource pending)
    {
        try
        {
            await Task.Delay(TimeSpan.FromMilliseconds(400), pending.Token);
            await _speedWrites.WaitAsync(pending.Token);
            try
            {
                _pendingSpeed = null;
                await ExecuteRequestAsync(() => _api.SetSpeedAsync(speed, _lifetime));
            }
            finally
            {
                _speedWrites.Release();
            }
        }
        catch (OperationCanceledException) when (pending.IsCancellationRequested)
        {
        }
        finally
        {
            if (ReferenceEquals(_pendingSpeed, pending))
                _pendingSpeed = null;

            pending.Dispose();
        }
    }

    private async Task ExecuteRequestAsync(Func<Task> request)
    {
        try
        {
            await request();
        }
        catch (OperationCanceledException) when (_lifetime.IsCancellationRequested)
        {
        }
        catch (Exception ex)
        {
            IsConnected = false;
            Error = ex.Message;
        }
    }
}
