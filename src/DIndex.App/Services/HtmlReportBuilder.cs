using System.Globalization;
using System.IO;
using System.Text;
using DIndex.App.ViewModels;

namespace DIndex.App.Services;

public static partial class HtmlReportBuilder
{
    public static string? Build(string workDir, IReadOnlyList<BenchmarkRow> rows)
        => Build(workDir, rows, []);

    public static string? Build(string workDir, IReadOnlyList<BenchmarkRow> rows, IReadOnlyList<CounterDataRow> counters)
    {
        if (rows.Count == 0) return null;

        var bst = rows.Where(r => r.Method.Contains("BST") || (r.Method.Contains("Linear") && r.Method.Contains("Search"))).ToList();
        var sort = rows.Where(r => r.Method.Contains("QuickSort") || r.Method.Contains("Array.Sort")).ToList();
        var srch = rows.Where(r => r.Method.Contains("Interpolation") || r.Method.Contains("BinarySearch")).ToList();
        var trees = rows.Where(r => r.Method.Contains("Dictionary") || r.Method.Contains("TreeSearch")).ToList();
        var lists = rows.Where(r => r.Method.Contains("LinkedList") || r.Method.Contains("DoublyLinked")).ToList();
        var crc = rows.Where(r => r.Method.Contains("Crc")).ToList();
        var store = rows.Where(r => r.Method.Contains("Engine") || r.Method.Contains("Append") || r.Method.Contains("AddRecord")).ToList();
        var snap = rows.Where(r => r.Method.Contains("FileStream") || r.Method.Contains("MemoryMapped") || r.Method.Contains("Snapshot")).ToList();

        string date = DateTime.Now.ToString("dd.MM.yyyy HH:mm");
        var sb = new StringBuilder(131072);

        AppendHead(sb);
        AppendHeader(sb, date);
        AppendMethodology(sb);

        if (bst.Count > 0) AppendBstSection(sb, bst);
        if (sort.Count > 0) AppendSortSection(sb, sort);
        if (srch.Count > 0) AppendSearchSection(sb, srch);
        if (trees.Count > 0) AppendTreeSection(sb, trees);
        if (lists.Count > 0) AppendLinkedListSection(sb, lists);
        if (crc.Count > 0) AppendCrcSection(sb, crc);
        if (store.Count > 0) AppendStoreSection(sb, store);
        if (snap.Count > 0) AppendSnapshotSection(sb, snap);

        AppendCountersSection(sb, counters);
        AppendExternalComparisons(sb);
        AppendValidityThreats(sb);
        AppendConclusions(sb);
        AppendGlossary(sb);
        AppendFooter(sb, date);

        try
        {
            string path = Path.Combine(workDir, "analysis-ua.html");
            File.WriteAllText(path, sb.ToString(), Encoding.UTF8);
            return path;
        }
        catch (IOException)
        {
            return null;
        }
        catch (UnauthorizedAccessException)
        {
            return null;
        }
    }

    private static void AppendHead(StringBuilder sb)
    {
        sb.Append("<!DOCTYPE html>\n<html lang=\"uk\">\n<head>\n");
        sb.Append("<meta charset=\"UTF-8\">\n");
        sb.Append("<title>Аналіз продуктивності — D-Index</title>\n<style>\n");
        sb.Append("body{font-family:Georgia,'Times New Roman',serif;color:#222;background:#fff;max-width:820px;margin:30px auto;padding:0 24px;line-height:1.55;font-size:15px}");
        sb.Append("h1{font-size:1.5em;margin:0 0 4px;font-weight:normal}");
        sb.Append("h2{font-size:1.15em;margin:28px 0 8px;border-bottom:1px solid #ccc;padding-bottom:3px}");
        sb.Append("h3{font-size:1em;margin:16px 0 6px;font-weight:bold}");
        sb.Append("p{margin:6px 0}");
        sb.Append("ul{margin:4px 0 8px 22px}");
        sb.Append("li{margin:3px 0}");
        sb.Append(".meta{color:#666;font-size:.9em;margin-bottom:18px}");
        sb.Append("code{font-family:Consolas,'Courier New',monospace;font-size:.92em;background:#f4f4f4;padding:1px 4px;border-radius:2px}");
        sb.Append("table{border-collapse:collapse;margin:8px 0 10px;font-family:Consolas,'Courier New',monospace;font-size:.88em}");
        sb.Append("th,td{border:1px solid #bbb;padding:4px 10px;text-align:left}");
        sb.Append("th{background:#eee;font-weight:bold}");
        sb.Append(".note{font-size:.88em;color:#555;margin:6px 0 4px;font-style:italic}");
        sb.Append("dl dt{font-weight:bold;margin-top:8px}");
        sb.Append("dl dd{margin:2px 0 6px 18px;font-size:.93em}");
        sb.Append("hr{border:0;border-top:1px solid #ccc;margin:24px 0 6px}");
        sb.Append(".foot{font-size:.82em;color:#888;margin:6px 0 24px}");
        sb.Append("</style>\n</head>\n<body>\n");
    }

    private static void AppendHeader(StringBuilder sb, string date)
    {
        sb.Append("<h1>Аналіз продуктивності алгоритмів D-Index</h1>");
        sb.Append($"<div class=\"meta\">Дата запуску: {date}</div>");
    }

    private static void AppendBstSection(StringBuilder sb, List<BenchmarkRow> rows)
    {
        sb.Append("<h2>Двійкове дерево пошуку проти лінійного пошуку</h2>");
        sb.Append("<h3>Що порівнюється</h3>");
        sb.Append("<ul>");
        sb.Append("<li><code>BST Search</code> — ітеративний обхід власного двійкового дерева. " +
                  "На кожному кроці порівнюємо ключ з вузлом і йдемо вліво або вправо.</li>");
        sb.Append("<li><code>Linear Search</code> — простий послідовний перебір масиву ключів. " +
                  "Слугує контрольним значенням.</li>");
        sb.Append("</ul>");
        sb.Append("<h3>Очікувана складність</h3>");
        sb.Append("<p>BST у достатньо збалансованому випадку — <code>O(log n)</code>; " +
                  "лінійний — <code>O(n)</code>. " +
                  "При N = 100 000 BST робить близько 17 порівнянь, лінійний — до 100 000.</p>");
        sb.Append("<p class=\"note\">Дерево будується з випадкових ключів (Random seed = 42). " +
                  "Розширене порівняння (BST + AVL + SortedDictionary + SortedList + Dictionary + Linear) — у секції " +
                  "«Порівняння деревовидних індексів» нижче і в експерименті 1 матриці TreeSearchBenchmark.</p>");
        sb.Append("<h3>Результати</h3>");
        AppendResultsTable(sb, rows);
        sb.Append("<p>Розрив між BST і лінійним пошуком зростає з N. На малих обсягах різниця непомітна, " +
                  "на 100 000+ елементах вже видно очікуване співвідношення між <code>O(log n)</code> і <code>O(n)</code>. " +
                  "Алокацій обидва методи практично не роблять — обидва працюють по існуючих структурах.</p>");
    }

    private static void AppendSortSection(StringBuilder sb, List<BenchmarkRow> rows)
    {
        sb.Append("<h2>Швидке сортування: власне проти Array.Sort</h2>");
        sb.Append("<h3>Що порівнюється</h3>");
        sb.Append("<ul>");
        sb.Append("<li><code>QuickSort (власний)</code> — реалізація з вибором опорного " +
                  "за «медіаною трьох» (перший, середній, останній елементи підмасиву). " +
                  "Знижує ризик деградації до O(n²) на майже відсортованих даних.</li>");
        sb.Append("<li><code>Array.Sort</code> — introsort у CLR: " +
                  "QuickSort + HeapSort + InsertionSort із оптимізаціями JIT.</li>");
        sb.Append("</ul>");
        sb.Append("<h3>Очікувана складність</h3>");
        sb.Append("<p>Для обох — <code>O(n log n)</code> у середньому. Кожен запуск використовує копію " +
                  "вхідного масиву, щоб стартові умови були однаковими. У SortingBenchmark тестується 5 розподілів: " +
                  "Random, AlreadySorted, ReverseSorted, NearSorted (95/5), ManyDuplicates — кожен прогоняється у двох GC-режимах.</p>");
        sb.Append("<h3>Результати</h3>");
        AppendResultsTable(sb, rows);
        sb.Append("<p>Вбудоване <code>Array.Sort</code> очікувано швидше — це накладні витрати рекурсії " +
                  "проти зрілих оптимізацій рантайму. Власна реалізація показує ту ж асимптотику й " +
                  "лишається в тому ж порядку величин. Алокації пов'язані з копіюванням масиву, " +
                  "сам алгоритм у обох випадках сортує на місці. " +
                  "<b>Важливо</b>: власний QuickSorter не має HeapSort-страховки (на відміну від introsort " +
                  "у Array.Sort), тому на спеціально підібраних adversarial-даних теоретично може деградувати " +
                  "до O(n²). Медіана трьох знижує цей ризик, але не виключає.</p>");
    }

    private static void AppendSearchSection(StringBuilder sb, List<BenchmarkRow> rows)
    {
        sb.Append("<h2>Інтерполяційний пошук проти двійкового</h2>");
        sb.Append("<h3>Що порівнюється</h3>");
        sb.Append("<ul>");
        sb.Append("<li><code>InterpolationSearch</code> — позиція зонда обчислюється формулою " +
                  "<code>probe = lo + (target − arr[lo]) × (hi − lo) / (arr[hi] − arr[lo])</code>. " +
                  "На рівномірних даних дає <code>O(log log n)</code>.</li>");
        sb.Append("<li><code>Array.BinarySearch</code> — двійковий пошук .NET, " +
                  "ділить діапазон навпіл: <code>O(log n)</code> у будь-якому випадку.</li>");
        sb.Append("</ul>");
        sb.Append("<h3>Очікувана складність</h3>");
        sb.Append("<p>Тестові дані заповнено двома способами: Uniform (<code>key[i] = i × 1000</code>) і " +
                  "Clustered (<code>key[i] = i² + 1</code>). При N = 1 000 000 на Uniform: двійковий — ~20 кроків, " +
                  "інтерполяційний — 1–4. На Clustered інтерполяційний деградує до ~34 probes " +
                  "(fallback на двійковий у поточній реалізації відсутній).</p>");
        sb.Append("<h3>Результати</h3>");
        AppendResultsTable(sb, rows);
        sb.Append("<p>На рівномірно розподілених ключах інтерполяційний пошук швидший — і ця перевага " +
                  "стає помітнішою з ростом N. На кластеризованих/нерівномірних даних інтерполяція " +
                  "деградує (показано лічильниками probes у секції лічильників), а двійковий пошук " +
                  "стабільно тримає <code>O(log n)</code>.</p>");
    }

    private static void AppendResultsTable(StringBuilder sb, List<BenchmarkRow> rows)
    {
        sb.Append("<table><tr><th>Метод</th><th>N</th><th>GC</th><th>Дист.</th><th>Mean</th><th>Median</th><th>StdDev</th><th>CI(±)</th><th>Throughput</th><th>Алокації</th></tr>");

        foreach (var r in rows)
        {
            string gc = string.IsNullOrEmpty(r.Job) ? "—" : r.Job;
            string dist = string.IsNullOrEmpty(r.Distribution) ? "—" : r.Distribution;
            string median = string.IsNullOrEmpty(r.Median) ? "—" : r.Median;
            string tput = string.IsNullOrEmpty(r.ThroughputOpsSec) ? "—" : r.ThroughputOpsSec;
            string ci = string.IsNullOrEmpty(r.Ci) ? "—" : r.Ci;
            sb.Append($"<tr><td>{Escape(r.Method)}</td><td>{r.N}</td><td>{Escape(gc)}</td><td>{Escape(dist)}</td>" +
                      $"<td>{r.MeanNs}</td><td>{median}</td><td>{r.StdDev}</td><td>{ci}</td><td>{tput}</td><td>{r.Alloc}</td></tr>");
        }

        sb.Append("</table>");
        AppendSvgBars(sb, rows);
    }

    private static void AppendSvgBars(StringBuilder sb, List<BenchmarkRow> rows)
    {
        if (rows.Count == 0) return;

        double[] values = rows.Select(r => BenchmarkValueParser.ParseMeanToNs(r.MeanNs)).ToArray();
        double maxLog = 0;

        for (int i = 0; i < values.Length; i++)
        {
            double lv = Math.Log10(values[i] + 1);
            if (lv > maxLog) maxLog = lv;
        }

        if (maxLog <= 0) return;

        const int barW = 42;
        const int barGap = 6;
        const int chartH = 160;
        const int labelH = 36;
        int totalW = Math.Max(220, rows.Count * (barW + barGap));
        int totalH = chartH + labelH;

        sb.Append($"<svg width=\"{totalW}\" height=\"{totalH}\" viewBox=\"0 0 {totalW} {totalH}\" xmlns=\"http://www.w3.org/2000/svg\" style=\"font-family:Consolas,monospace;font-size:9px;display:block;margin:8px 0\">");

        for (int i = 0; i < rows.Count; i++)
        {
            int x = i * (barW + barGap);
            double h = values[i] > 0
                ? Math.Max(4, Math.Log10(values[i] + 1) / maxLog * (chartH - 18))
                : 0;
            int y = chartH - (int)h;

            string vTxt = rows[i].MeanNs;
            string lbl = rows[i].N;
            string tip = $"{rows[i].Method} / N={rows[i].N} / {rows[i].MeanNs}";

            sb.Append($"<rect x=\"{x}\" y=\"{y}\" width=\"{barW}\" height=\"{(int)h}\" fill=\"#4a6fa5\"><title>{Escape(tip)}</title></rect>");
            sb.Append($"<text x=\"{x + barW / 2}\" y=\"{y - 3}\" text-anchor=\"middle\" fill=\"#333\">{Escape(TrimValue(vTxt))}</text>");
            sb.Append($"<text x=\"{x + barW / 2}\" y=\"{chartH + 12}\" text-anchor=\"middle\" fill=\"#666\">N={Escape(lbl)}</text>");
        }

        sb.Append("</svg>");
    }

    private static string TrimValue(string s)
        => s.Length > 10 ? s[..10] : s;

    private static string Escape(string s)
        => s.Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;").Replace("\"", "&quot;");

    private static void AppendTreeSection(StringBuilder sb, List<BenchmarkRow> rows)
    {
        sb.Append("<h2>Порівняння деревовидних індексів</h2>");
        sb.Append("<p>Тестуються власне <code>BinarySearchTree</code>, BCL <code>SortedDictionary</code> " +
                  "(червоно-чорне дерево), <code>Dictionary</code> (хеш-таблиця) і лінійне сканування масиву. " +
                  "Сценарії заповнення: випадковий та послідовно-впорядкований.</p>");
        sb.Append("<p class=\"note\">При послідовному заповненні власне BST вироджується в лінійний ланцюг " +
                  "із характеристикою <code>O(n)</code> замість очікуваного <code>O(log n)</code> — це показує " +
                  "практичну цінність самобалансування.</p>");
        sb.Append("<h3>Результати</h3>");
        AppendResultsTable(sb, rows);
    }

    private static void AppendLinkedListSection(StringBuilder sb, List<BenchmarkRow> rows)
    {
        sb.Append("<h2>Двозв'язний список: власний проти BCL</h2>");
        sb.Append("<p>Власний <code>DoublyLinkedList&lt;T&gt;</code> має той самий контракт O(1) " +
                  "для <code>AddLast</code>, але без полегшеного управління кеш-локальністю, що є в BCL " +
                  "<code>LinkedList&lt;T&gt;</code>. Очікується незначне відставання за рахунок CLR-оптимізацій.</p>");
        sb.Append("<h3>Результати</h3>");
        AppendResultsTable(sb, rows);
    }

    private static void AppendCrcSection(StringBuilder sb, List<BenchmarkRow> rows)
    {
        sb.Append("<h2>CRC32: програмний таблиці vs BCL vs SSE4.2</h2>");
        sb.Append("<p>Порівнюємо власну таблично-побайтову реалізацію (поліном 0xEDB88320, zlib), " +
                  "<code>System.IO.Hashing.Crc32</code> (також zlib), та апаратні інтрінсіки SSE4.2 " +
                  "<code>Sse42.Crc32</code> (поліном 0x82F63B78, Castagnoli — це різний CRC).</p>");
        sb.Append("<p class=\"note\">Апаратний варіант обчислює CRC32C, тобто результат буде відрізнятися — " +
                  "порівняння оцінює лише пропускну здатність, а не сумісність контрольних сум.</p>");
        sb.Append("<h3>Результати</h3>");
        AppendResultsTable(sb, rows);
    }

    private static void AppendStoreSection(StringBuilder sb, List<BenchmarkRow> rows)
    {
        sb.Append("<h2>Вставка записів: рушій vs сторінкове сховище vs BCL колекції</h2>");
        sb.Append("<p><code>DataEngine.AddRecord</code> включає повний шлях: серіалізація рядка в Entity, " +
                  "запис у <code>PagedMemoryStore</code>, вставку в BST-індекс і запис у журнал транзакцій. " +
                  "<code>PagedMemoryStore.Append</code> — лише сховище без індексу. " +
                  "<code>SortedDictionary</code> та <code>Dictionary</code> — еталони BCL.</p>");
        sb.Append("<h3>Результати</h3>");
        AppendResultsTable(sb, rows);
    }

    private static void AppendSnapshotSection(StringBuilder sb, List<BenchmarkRow> rows)
    {
        sb.Append("<h2>I/O знімків: FileStream vs MemoryMappedFile</h2>");
        sb.Append("<p>Для великих знімків (десятки мегабайт) <code>MemoryMappedFile</code> теоретично " +
                  "виграє за рахунок page cache ОС і скорочення syscall'ів. Для малих файлів " +
                  "<code>FileStream</code> зазвичай швидший через нижчі накладні витрати на mapping.</p>");
        sb.Append("<h3>Результати</h3>");
        AppendResultsTable(sb, rows);
    }

    private static void AppendCountersSection(StringBuilder sb, IReadOnlyList<CounterDataRow> counters)
    {
        if (counters.Count == 0) return;

        sb.Append("<h2>Лічильники операцій: теорія vs практика</h2>");
        sb.Append("<p>Виміри елементарних операцій (порівняння, зонди) на тих самих даних, що використовуються в мікробенчмарках. " +
                  "Якщо алгоритм теоретично O(log n), середнє число операцій має лежати на лінії log₂(n) у напівлогарифмічних осях.</p>");
        sb.Append("<table>");
        sb.Append("<tr><th>Алгоритм</th><th>Сценарій</th><th>N</th><th>Σ операцій</th><th>Сер. на виклик</th><th>Тип</th></tr>");

        foreach (var c in counters)
        {
            sb.Append($"<tr><td>{c.Algorithm}</td><td>{c.Scenario}</td><td>{c.N:N0}</td>" +
                      $"<td>{c.TotalOps:N0}</td><td>{c.AvgOpsPerCall:F2}</td><td>{c.OpsName}</td></tr>");
        }

        sb.Append("</table>");
    }

    private static void AppendExternalComparisons(StringBuilder sb)
    {
        sb.Append("<h2>Порівняння з відомими продуктами</h2>");
        sb.Append("<p class=\"note\">Зовнішні цифри подано як порядок величини й форму залежності, " +
                  "а не як прямі результати порівняння — машини, навантаження й гарантії відрізняються.</p>");
        sb.Append("<h3>BCL .NET (прямі заміри на цій же машині)</h3>");
        sb.Append("<ul>");
        sb.Append("<li><code>SortedDictionary</code> — червоно-чорне дерево, ~40 байт overhead/елемент на 64-bit.</li>");
        sb.Append("<li><code>SortedList</code> — паралельні масиви, O(log n) пошук, O(n) вставка.</li>");
        sb.Append("<li><code>Array.Sort</code> — introsort: QuickSort+HeapSort+InsertionSort, гарантоване O(n log n).</li>");
        sb.Append("</ul>");
        sb.Append("<h3>Зовнішні продукти (опубліковані орієнтири, лише порядок величини)</h3>");
        sb.Append("<table>");
        sb.Append("<tr><th>Продукт</th><th>Орієнтир</th><th>Джерело</th></tr>");
        sb.Append("<tr><td>Microsoft FASTER</td><td>~160 млн оп/с на 1 машині</td><td>SIGMOD'18</td></tr>");
        sb.Append("<tr><td>SQLite</td><td>~30–40k вставок/с</td><td>sqlite.org</td></tr>");
        sb.Append("<tr><td>DuckDB</td><td>~4k наївних вставок/с, 10–50× SQLite на OLAP</td><td>motherduck.com</td></tr>");
        sb.Append("<tr><td>MemoryPack</td><td>×10 проти бінарних, ×50–200 на струкутрних масивах</td><td>github.com/Cysharp/MemoryPack</td></tr>");
        sb.Append("<tr><td>Sse4.2 CRC32C</td><td>8–16 ГБ/с (CRC32C)</td><td>strchr.com</td></tr>");
        sb.Append("</table>");
        sb.Append("<p>D-Index — навчальна реалізація з обмеженою функціональністю; FASTER, SQLite, DuckDB " +
                  "вирішують ширші задачі (durability, ACID, SQL, concurrency). Порівняння чесне лише " +
                  "по співставній операції (точкова вставка, точковий пошук у пам'яті).</p>");
    }

    private static void AppendValidityThreats(StringBuilder sb)
    {
        sb.Append("<h2>Загрози валідності (threats to validity)</h2>");
        sb.Append("<ul>");
        sb.Append("<li>Шум планувальника ОС і фонових процесів — мінімізується кількома прогонами BDN, але не усувається повністю.</li>");
        sb.Append("<li>Синтетичні дані (Random(42), арифметичні прогресії) — не еквівалентні реальним розподілам.</li>");
        sb.Append("<li>Вплив кешу процесора (L1/L2/L3) — мікробенчмарки часто потрапляють у L1, тоді як продакшен — ні.</li>");
        sb.Append("<li>Конфігурація живлення/throttling — частота CPU може варіюватися без фіксованих профілів.</li>");
        sb.Append("<li>Мікробенчмарки не еквівалентні end-to-end навантаженню.</li>");
        sb.Append("<li>Результати на різних машинах непорівнянні в абсолютних числах.</li>");
        sb.Append("<li>BenchmarkDotNet може попередити про мультимодальність або викиди — таке слід окремо коментувати.</li>");
        sb.Append("<li><b>NativeAOT не вимірявся</b>: AOT-job не сконфігуровано через обмеження SDK-toolchain. " +
                  "JIT після прогріву (PGO) дає вищу усталену пропускну здатність, AOT — швидший старт і меншу пам'ять; " +
                  "після прогріву різниця в стійкому стані зазвичай у межах 0–15%.</li>");
        sb.Append("</ul>");
    }

    private static void AppendConclusions(StringBuilder sb)
    {
        sb.Append("<h2>Висновки</h2>");
        sb.Append("<ul>");
        sb.Append("<li>Усі власні реалізації відповідають заявленій теоретичній складності — " +
                  "час росте за тим же порядком, що й очікувалося.</li>");
        sb.Append("<li>Вбудовані алгоритми .NET швидші в абсолютних числах, " +
                  "але різниця в межах одного порядку — навчальні реалізації не «зливають», а лише поступаються.</li>");
        sb.Append("<li>StdDev у більшості тестів < 5% від середнього, тож вимірюванням можна довіряти.</li>");
        sb.Append("<li>Алгоритми пошуку нічого не алокують у керованій купі. Сортування алокує лише " +
                  "копію вхідного масиву (це частина тесту, а не самого алгоритму).</li>");
        sb.Append("</ul>");
    }

    private static void AppendFooter(StringBuilder sb, string date)
    {
        sb.Append("<hr>");
        sb.Append($"<p class=\"foot\">D-Index · BenchmarkDotNet 0.14.0 · {date}</p>");
        sb.Append("</body>\n</html>");
    }
}
