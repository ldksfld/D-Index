using System.Windows.Input;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using DIndex.Core.Application;
using DIndex.Core.Application.Interfaces;

namespace DIndex.App.ViewModels;

public sealed partial class MainViewModel : ObservableObject, IDisposable
{
    private readonly IDataEngine _engine;

    public DashboardViewModel Dashboard { get; }
    public SearchViewModel Search { get; }
    public RecordsViewModel Records { get; }
    public ImportViewModel Import { get; }
    public LogViewModel Log { get; }
    public SnapshotViewModel Snapshot { get; }
    public BenchmarkViewModel Benchmark { get; }

    [ObservableProperty] private BaseViewModel _currentPage;
    [ObservableProperty] private int _navIndex;

    public MainViewModel()
    {
        _engine = new DataEngine();

        Dashboard = new DashboardViewModel(_engine);
        Search = new SearchViewModel(_engine);
        Records = new RecordsViewModel(_engine);
        Import = new ImportViewModel(_engine);
        Log = new LogViewModel(_engine);
        Snapshot = new SnapshotViewModel(_engine);
        Benchmark = new BenchmarkViewModel();

        _currentPage = Dashboard;

        if (Dashboard.RefreshCommand.CanExecute(null))
            Dashboard.RefreshCommand.Execute(null);
    }

    private void NavigateTo(BaseViewModel page, int index, ICommand? onActivate = null)
    {
        CurrentPage = page;
        NavIndex = index;

        if (onActivate is not null && onActivate.CanExecute(null))
            onActivate.Execute(null);
    }

    [RelayCommand]
    private void NavigateDashboard() => NavigateTo(Dashboard, 0, Dashboard.RefreshCommand);

    [RelayCommand]
    private void NavigateSearch() => NavigateTo(Search, 1);

    [RelayCommand]
    private void NavigateRecords() => NavigateTo(Records, 2, Records.LoadPageCommand);

    [RelayCommand]
    private void NavigateImport() => NavigateTo(Import, 3);

    [RelayCommand]
    private void NavigateLog() => NavigateTo(Log, 4, Log.RefreshCommand);

    [RelayCommand]
    private void NavigateSnapshot() => NavigateTo(Snapshot, 5);

    [RelayCommand]
    private void NavigateBenchmark() => NavigateTo(Benchmark, 6);

    public void Dispose()
    {
        Benchmark.Dispose();
        (_engine as IDisposable)?.Dispose();
    }
}
