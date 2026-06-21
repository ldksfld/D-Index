using System.Runtime.InteropServices;
using System.Text;

namespace DIndex.App.Services;

public static partial class HtmlReportBuilder
{
    private static void AppendMethodology(StringBuilder sb)
    {
        sb.Append("<h2>Методологія та оточення</h2>");
        sb.Append("<p>Вимірювання виконано бібліотекою BenchmarkDotNet 0.14.0 у конфігурації Release " +
                  "з обов'язковим прогрівом JIT. Кожен тест проганяється кілька разів, статистичний " +
                  "рушій perfolizer/pragmastat обчислює повний набір характеристик розподілу.</p>");
        AppendEnvironment(sb);
        AppendBdnStatistics(sb);
        sb.Append("<p>Порівнюються власні реалізації структур даних і алгоритмів із аналогами " +
                  "стандартної бібліотеки .NET. Цілі — перевірити асимптотику на практиці " +
                  "та оцінити, наскільки навчальний код програє або перевищує системний.</p>");
    }

    private static void AppendEnvironment(StringBuilder sb)
    {
        string osDescription = RuntimeInformation.OSDescription;
        string osArch = RuntimeInformation.OSArchitecture.ToString();
        string procArch = RuntimeInformation.ProcessArchitecture.ToString();
        string fwk = RuntimeInformation.FrameworkDescription;
        int logicalCores = Environment.ProcessorCount;
        string cpuId = Environment.GetEnvironmentVariable("PROCESSOR_IDENTIFIER") ?? "n/a";
        bool isServerGc = System.Runtime.GCSettings.IsServerGC;
        long totalMem = GC.GetGCMemoryInfo().TotalAvailableMemoryBytes;
        string ramText = totalMem > 0 ? $"{totalMem / (1024 * 1024 * 1024):N0} ГБ" : "n/a";

        sb.Append("<h3>Оточення</h3>");
        sb.Append("<table>");
        sb.Append($"<tr><th>ОС</th><td>{Escape(osDescription)} ({osArch})</td></tr>");
        sb.Append($"<tr><th>Архітектура процесу</th><td>{procArch}</td></tr>");
        sb.Append($"<tr><th>Логічних ядер</th><td>{logicalCores}</td></tr>");
        sb.Append($"<tr><th>CPU (PROCESSOR_IDENTIFIER)</th><td>{Escape(cpuId)}</td></tr>");
        sb.Append($"<tr><th>RAM доступно</th><td>{ramText}</td></tr>");
        sb.Append($"<tr><th>.NET</th><td>{Escape(fwk)}</td></tr>");
        sb.Append($"<tr><th>GC у UI-процесі</th><td>{(isServerGc ? "Server" : "Workstation")}</td></tr>");
        sb.Append("</table>");
        sb.Append("<p class=\"note\">Бенчмарк-процес запускається окремо BenchmarkDotNet — режим GC " +
                  "(Server/Workstation) задається в його конфігурації, не в UI. Заголовок BDN-звіту " +
                  "у *-report.html містить точну модель CPU й параметри середовища прогону.</p>");
    }

    private static void AppendBdnStatistics(StringBuilder sb)
    {
        sb.Append("<h3>Статистики BenchmarkDotNet</h3>");
        sb.Append("<p>Для кожного методу збирається повний набір характеристик розподілу: " +
                  "<code>Min</code>, <code>Q1</code>, <code>Median</code>, <code>Mean</code>, " +
                  "<code>Q3</code>, <code>Max</code>, нижній/верхній паркани, IQR, " +
                  "<code>StdErr</code>, дисперсія, <code>StdDev</code>, skewness, kurtosis, " +
                  "довірчий інтервал (за замовчуванням 99,9%) і перцентилі P0/P25/P50/P67/P80/P85/P90/P95/P100.</p>");
        sb.Append("<p>Кількість ітерацій підбирається евристично (типово ~15), збільшується за потреби " +
                  "для досягнення цільової похибки. Орієнтир довіри: <code>StdDev/Mean &lt; 5%</code>.</p>");
    }
}
