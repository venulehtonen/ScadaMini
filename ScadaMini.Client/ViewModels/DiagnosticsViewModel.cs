using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ScadaMini.Client.Models;
using ScadaMini.Client.Services;

namespace ScadaMini.Client.ViewModels;

public partial class DiagnosticsViewModel(IDeviceApi api, IDiagnosticReportStore reports) : ObservableObject
{
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(RefreshCommand), nameof(RunFanTestCommand))]
    private bool _isBusy;

    [ObservableProperty]
    private string? _error;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(FaultHistoryStatus))]
    private FaultEvent[]? _faultHistory;

    [ObservableProperty]
    private FanTestResult[] _savedReports = [];

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(TestStatus))]
    private FanTestResult? _selectedReport;

    public string TestStatus => SelectedReport?.Summary ?? "Inga sparade fläkttest.";
    public string FaultHistoryStatus => FaultHistory switch
    {
        null => "Ingen larmhistorik har hämtats.",
        { Length: 0 } => "Inga larm registrerade.",
        _ => ""
    };

    private bool CanRequest() => !IsBusy;

    [RelayCommand(CanExecute = nameof(CanRequest))]
    private Task RefreshAsync(CancellationToken ct) => RequestAsync(async () =>
    {
        await LoadReportsAsync(SelectedReport, ct);
        var diagnostics = await api.GetDiagnosticsAsync(ct);
        FaultHistory = diagnostics.FaultHistory;
        if (diagnostics.LatestTest is { } report)
        {
            await reports.SaveAsync(report);
            await LoadReportsAsync(SelectedReport, ct);
        }
    }, ct);

    [RelayCommand(CanExecute = nameof(CanRequest))]
    private Task RunFanTestAsync(CancellationToken ct) => RequestAsync(async () =>
    {
        var report = await api.RunFanTestAsync(ct);
        await reports.SaveAsync(report);
        await LoadReportsAsync(report, ct);
        FaultHistory = (await api.GetDiagnosticsAsync(ct)).FaultHistory;
    }, ct);

    private async Task LoadReportsAsync(FanTestResult? preferred, CancellationToken ct)
    {
        SavedReports = await reports.ReadAllAsync(ct);
        SelectedReport = preferred is null ? SavedReports.FirstOrDefault() :
            SavedReports.FirstOrDefault(report => report.Id == preferred.Id &&
                (report.Id != Guid.Empty || report.Timestamp == preferred.Timestamp))
            ?? SavedReports.FirstOrDefault();
    }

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
        catch (HttpRequestException ex)
        {
            Error = $"FanApp kunde inte nås eller svarade med ett fel. {ex.Message}";
        }
        catch (OperationCanceledException)
        {
            Error = "FanApp svarade inte i tid.";
        }
        catch (Exception ex)
        {
            Error = $"Kunde inte uppdatera diagnostiken. {ex.Message}";
        }
        finally
        {
            IsBusy = false;
        }
    }
}
