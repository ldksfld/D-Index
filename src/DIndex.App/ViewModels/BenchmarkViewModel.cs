using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Text;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using DIndex.App.Services;

namespace DIndex.App.ViewModels;

public sealed partial class BenchmarkViewModel : BaseViewModel, IDisposable
{
    [ObservableProperty] private bool _scenarioBstLinear = true;
    [ObservableProperty] private bool _scenarioQuickSort = true;
    [ObservableProperty] private bool _scenarioInterpolation;
    [ObservableProperty] private bool _scenarioTreeSearch;
    [ObservableProperty] private bool _scenarioLinkedList;
    [ObservableProperty] private bool _scenarioStoreInsert;
    [ObservableProperty] private bool _scenarioSnapshotIo;
    [ObservableProperty] private bool _scenarioCrc32;

    [ObservableProperty] private bool _n1k = true;
    [ObservableProperty] private bool _n10k = true;
    [ObservableProperty] private bool _n100k = true;
    [ObservableProperty] private bool _n1m;

    [ObservableProperty] private bool _gcWorkstation = true;
    [ObservableProperty] private bool _gcServer = true;
    [ObservableProperty] private bool _collectCounters = true;

    [ObservableProperty] private bool _distRandom = true;
    [ObservableProperty] private bool _distAlreadySorted = true;
    [ObservableProperty] private bool _distReverseSorted = true;
    [ObservableProperty] private bool _distNearSorted = true;
    [ObservableProperty] private bool _distManyDuplicates = true;
    [ObservableProperty] private bool _distUniform = true;
    [ObservableProperty] private bool _distClustered = true;
    [ObservableProperty] private bool _distSorted = true;

    public HashSet<string> DistributionFilter
    {
        get
        {
            var s = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            if (DistRandom) s.Add("Random");
            if (DistAlreadySorted) s.Add("AlreadySorted");
            if (DistReverseSorted) s.Add("ReverseSorted");
            if (DistNearSorted) s.Add("NearSorted");
            if (DistManyDuplicates) s.Add("ManyDuplicates");
            if (DistUniform) s.Add("Uniform");
            if (DistClustered) s.Add("Clustered");
            if (DistSorted) s.Add("Sorted");
            return s;
        }
    }

    [ObservableProperty] private string _progressText = "Готовий до запуску. Оберіть сценарії та натисніть «Запустити аналіз».";
    [ObservableProperty] private string _elapsedText = "";
    [ObservableProperty] private string _exePathDisplay = "";
    [ObservableProperty] private string _reportPath = "";
    [ObservableProperty] private bool _hasReport;
    [ObservableProperty] private bool _hasRows;
    [ObservableProperty] private string _excelPath = "";
    [ObservableProperty] private bool _hasExcel;
    [ObservableProperty] private string _markdownPath = "";
    [ObservableProperty] private bool _hasMarkdown;
    [ObservableProperty] private string _latexPath = "";
    [ObservableProperty] private bool _hasLatex;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(CancelRunCommand))]
    private bool _canCancel;

    private CancellationTokenSource? _cts;
    private Process? _proc;

    public ObservableCollection<BenchmarkRow> Rows { get; } = new();
    public ObservableCollection<BenchmarkBar> Bars { get; } = new();
    public ObservableCollection<CounterDataRow> Counters { get; } = new();

    [ObservableProperty] private bool _hasCounters;

    public BenchmarkViewModel()
    {
        Rows.CollectionChanged += (_, _) =>
        {
            HasRows = Rows.Count > 0;
            RebuildBars();
        };
        Counters.CollectionChanged += (_, _) => HasCounters = Counters.Count > 0;
    }

    [RelayCommand]
    private async Task RunBenchmarksAsync()
    {
        if (IsBusy)
            return;

        if (!ScenarioBstLinear && !ScenarioQuickSort && !ScenarioInterpolation
            && !ScenarioTreeSearch && !ScenarioLinkedList && !ScenarioStoreInsert
            && !ScenarioSnapshotIo && !ScenarioCrc32)
        {
            SetError("Оберіть хоча б один сценарій для аналізу.");
            return;
        }

        if (!N1k && !N10k && !N100k && !N1m)
        {
            SetError("Оберіть хоча б один розмір N.");
            return;
        }

        ClearError();
        Rows.Clear();
        HasReport = false;
        ReportPath = "";
        ExePathDisplay = "";
        ElapsedText = "";
        ProgressText = "Шукаємо виконуваний файл бенчмарку...";

        string? benchExe = BenchmarkExeLocator.Find();

        if (benchExe is null)
        {
            ProgressText = "";
            SetError(
                "Не знайдено DIndex.Benchmarks.exe.\n" +
                "Спочатку зберіть проєкт бенчмарків командою:\n" +
                "    dotnet build src/DIndex.Benchmarks -c Release\n" +
                "Файл повинен з'явитися за шляхом:\n" +
                "    src/DIndex.Benchmarks/bin/Release/net9.0/DIndex.Benchmarks.exe");
            return;
        }

        ExePathDisplay = benchExe;
        IsBusy = true;
        CanCancel = true;
        _cts = new CancellationTokenSource();
        var sw = Stopwatch.StartNew();
        DateTime runStartedAtUtc = DateTime.UtcNow;

        try
        {
            string args = BuildArgs();
            string workDir = Path.GetDirectoryName(benchExe) ?? AppDomain.CurrentDomain.BaseDirectory;

            ProgressText = $"Запуск: DIndex.Benchmarks.exe {args}";

            var psi = new ProcessStartInfo(benchExe, args)
            {
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                CreateNoWindow = true,
                WorkingDirectory = workDir,
            };

            _proc = Process.Start(psi);

            if (_proc is null)
            {
                SetError("Не вдалося запустити процес бенчмарку.");
                return;
            }

            var elapsedTask = Task.Run(async () =>
            {
                try
                {
                    while (_proc is { HasExited: false })
                    {
                        var ts = sw.Elapsed;
                        ElapsedText = $"Минуло: {ts:hh\\:mm\\:ss}";
                        await Task.Delay(500, _cts.Token);
                    }
                }
                catch (OperationCanceledException) { }
            }, _cts.Token);

            _ = Task.Run(async () =>
            {
                try
                {
                    string? errLine;
                    while ((errLine = await _proc.StandardError.ReadLineAsync(_cts.Token)) != null)
                    {
                        if (!string.IsNullOrWhiteSpace(errLine))
                            ProgressText = "[stderr] " + Truncate(errLine, 220);
                    }
                }
                catch (OperationCanceledException) { }
                catch (IOException) { }
            }, _cts.Token);

            string? line;
            while ((line = await _proc.StandardOutput.ReadLineAsync(_cts.Token)) != null)
            {
                if (!string.IsNullOrWhiteSpace(line))
                    ProgressText = Truncate(line, 220);
            }

            await _proc.WaitForExitAsync(_cts.Token);
            await elapsedTask;
            sw.Stop();

            int exitCode = _proc.ExitCode;

            ParseResults(workDir, runStartedAtUtc);

            if (CollectCounters)
            {
                await RunCountersAsync(benchExe, workDir);
            }

            LoadCounters(workDir);

            if (Rows.Count > 0)
            {
                string? uaReport = HtmlReportBuilder.Build(workDir, Rows, Counters);
                if (uaReport != null)
                {
                    ReportPath = uaReport;
                    HasReport = true;
                }
                else
                {
                    FindHtmlReport(workDir);
                }
                ProgressText = $"Аналіз завершено. Знайдено результатів: {Rows.Count}.";
                ElapsedText = $"Загальний час: {sw.Elapsed:hh\\:mm\\:ss}";
            }
            else
            {
                FindHtmlReport(workDir);
                ProgressText = exitCode == 0
                    ? "Процес завершився, але результатів не знайдено. Перевірте, що сценарії запустилися."
                    : $"Процес завершився з кодом {exitCode}. Результатів не знайдено.";
                ElapsedText = $"Загальний час: {sw.Elapsed:hh\\:mm\\:ss}";
            }
        }
        catch (OperationCanceledException)
        {
            KillProcess();
            ProgressText = "Аналіз скасовано користувачем.";
            ElapsedText = $"Минуло: {sw.Elapsed:hh\\:mm\\:ss}";
            SetStatus("Аналіз скасовано.");
        }
        catch (Exception ex)
        {
            KillProcess();
            SetError($"Помилка під час аналізу: {ex.Message}");
        }
        finally
        {
            IsBusy = false;
            CanCancel = false;
            _proc?.Dispose();
            _proc = null;
            _cts?.Dispose();
            _cts = null;
        }
    }

    private void KillProcess()
    {
        try
        {
            _proc?.Kill(entireProcessTree: true);
        }
        catch (InvalidOperationException) { }
        catch (Win32Exception) { }
        catch (NotSupportedException) { }
    }

    [RelayCommand(CanExecute = nameof(CanCancel))]
    private void CancelRun()
    {
        try
        {
            _cts?.Cancel();
        }
        catch (ObjectDisposedException) { }

        KillProcess();
        ProgressText = "Скасовуємо процес...";
    }

    [RelayCommand]
    private void OpenReport()
    {
        if (!HasReport || string.IsNullOrEmpty(ReportPath))
            return;

        try
        {
            Process.Start(new ProcessStartInfo(ReportPath) { UseShellExecute = true });
        }
        catch (Exception ex)
        {
            SetError($"Не вдалося відкрити звіт: {ex.Message}");
        }
    }

    private static string Truncate(string s, int max)
        => s.Length <= max ? s : s[..max] + "…";

    private async Task RunCountersAsync(string benchExe, string workDir)
    {
        ProgressText = "Збираємо лічильники операцій...";

        try
        {
            var psi = new ProcessStartInfo(benchExe, "--counters")
            {
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                CreateNoWindow = true,
                WorkingDirectory = workDir
            };

            using var proc = Process.Start(psi);

            if (proc is null)
                return;

            await proc.WaitForExitAsync(_cts?.Token ?? CancellationToken.None);
        }
        catch (OperationCanceledException) { }
        catch (System.ComponentModel.Win32Exception) { }
        catch (InvalidOperationException) { }
    }

    private void LoadCounters(string workDir)
    {
        Counters.Clear();
        var dirs = new[]
        {
            Path.Combine(workDir, "BenchmarkDotNet.Artifacts", "counters"),
            Path.Combine(workDir, "counters")
        };

        foreach (var dir in dirs)
        {
            var rows = CounterCsvReader.ReadAll(dir);
            foreach (var r in rows)
                Counters.Add(r);
        }
    }

    private string BuildArgs()
    {
        var classFilters = new List<string>();

        if (ScenarioBstLinear) classFilters.Add("*.BstVsLinearBenchmark.*");
        if (ScenarioQuickSort) classFilters.Add("*.SortingBenchmark.*");
        if (ScenarioInterpolation) classFilters.Add("*.SearchBenchmark.*");
        if (ScenarioTreeSearch) classFilters.Add("*.TreeSearchBenchmark.*");
        if (ScenarioLinkedList) classFilters.Add("*.LinkedListBenchmark.*");
        if (ScenarioStoreInsert) classFilters.Add("*.StoreInsertBenchmark.*");
        if (ScenarioSnapshotIo) classFilters.Add("*.SnapshotIoBenchmark.*");
        if (ScenarioCrc32) classFilters.Add("*.Crc32Benchmark.*");

        var sb = new StringBuilder();

        if (classFilters.Count > 0)
            sb.Append("--filter ").Append(string.Join(' ', classFilters));

        return sb.ToString();
    }

    public void Dispose()
    {
        try
        {
            _cts?.Cancel();
        }
        catch (ObjectDisposedException) { }

        KillProcess();
        _proc?.Dispose();
        _cts?.Dispose();
    }
}
