using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ScadaMini.Client.Models;
using ScadaMini.Client.Services;

namespace ScadaMini.Client.ViewModels;

public partial class DiagnosticsViewModel(IDeviceApi api) : ObservableObject
{
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(RefreshCommand), nameof(RunFanTestCommand))]
    private bool _isBusy;

    [ObservableProperty]
    private string? _error;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(FaultHistoryStatus))]
    private FaultEvent[] _faultHistory = [];

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(TestStatus))]
    private FanTestResult? _latestTest;

    public string TestStatus => LatestTest?.Summary ?? "Komponenttestet har ännu inte körts.";
    public string FaultHistoryStatus => FaultHistory.Length == 0 ? "Inga larm registrerade." : "";

    private bool CanRequest() => !IsBusy;

    [RelayCommand(CanExecute = nameof(CanRequest))]
    private Task RefreshAsync(CancellationToken ct) => RequestAsync(async () =>
    {
        var diagnostics = await api.GetDiagnosticsAsync(ct);
        FaultHistory = diagnostics.FaultHistory;
        LatestTest = diagnostics.LatestTest;
    }, ct);

    [RelayCommand(CanExecute = nameof(CanRequest))]
    private Task RunFanTestAsync(CancellationToken ct) => RequestAsync(async () =>
    {
        LatestTest = await api.RunFanTestAsync(ct);
        FaultHistory = (await api.GetDiagnosticsAsync(ct)).FaultHistory;
    }, ct);

    private async Task RequestAsync(Func<Task> request, CancellationToken ct)
    {
        IsBusy = true;
        Error = null;
        try
        {
            await request();
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
        }
        catch (Exception ex)
        {
            Error = $"Kunde inte hämta diagnostik. {ex.Message}";
        }
        finally
        {
            IsBusy = false;
        }
    }
}
