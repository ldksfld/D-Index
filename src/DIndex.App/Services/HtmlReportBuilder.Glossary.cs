using System.Text;

namespace DIndex.App.Services;

public static partial class HtmlReportBuilder
{
    private static void AppendGlossary(StringBuilder sb)
    {
        sb.Append("<h2>Терміни</h2>");
        sb.Append("<dl>");
        sb.Append("<dt>Середній час (Mean)</dt><dd>Середнє арифметичне часу виконання по всіх ітераціях. " +
                  "Одиниці — нс, мкс або мс, залежно від величини.</dd>");
        sb.Append("<dt>Стандартне відхилення (StdDev)</dt><dd>Розкид результатів навколо середнього. " +
                  "Мале значення — стабільне виконання.</dd>");
        sb.Append("<dt>Алокації (Allocated)</dt><dd>Скільки байтів виділено в керованій купі за один виклик. " +
                  "«0 B» або «—» — алокацій немає.</dd>");
        sb.Append("<dt>O(log n)</dt><dd>Логарифмічна складність: подвоєння N додає лише один крок.</dd>");
        sb.Append("<dt>O(log log n)</dt><dd>Ітерований логарифм: ще повільніший ріст. " +
                  "Для N = 10⁶ — близько 4 кроків.</dd>");
        sb.Append("<dt>O(n log n)</dt><dd>Типова складність ефективного сортування.</dd>");
        sb.Append("<dt>JIT</dt><dd>Just-In-Time компілятор .NET, перетворює IL у машинний код перед виконанням.</dd>");
        sb.Append("<dt>BenchmarkDotNet</dt><dd>Бібліотека для мікробенчмаркингу .NET; робить прогрів JIT, " +
                  "статистичний аналіз і фільтрує шум.</dd>");
        sb.Append("<dt>Confidence Interval (CI)</dt><dd>Інтервал, у якому з заданою ймовірністю (зазвичай 99,9%) " +
                  "лежить істинне середнє. BDN обчислює його через perfolizer.</dd>");
        sb.Append("<dt>Throughput</dt><dd>Пропускна здатність — операцій/с або МБ/с. Обернена до часу однієї операції.</dd>");
        sb.Append("<dt>Workstation GC</dt><dd>Режим збирача сміття .NET, оптимізований для десктопних UI-додатків — " +
                  "коротші паузи, менше пам'яті, нижча пропускна.</dd>");
        sb.Append("<dt>Server GC</dt><dd>Режим GC з окремою купою на кожне логічне ядро — вища пропускна (+30% у одних тестах), " +
                  "більше пам'яті, довші паузи.</dd>");
        sb.Append("<dt>NativeAOT</dt><dd>Ahead-of-Time компіляція .NET без JIT — швидший старт, менше пам'яті, " +
                  "передбачуваність, ціною PGO-оптимізацій усталеного режиму.</dd>");
        sb.Append("<dt>Probe count</dt><dd>Кількість зондів-звернень до масиву під час пошуку. Метрика для порівняння " +
                  "двійкового та інтерполяційного пошуку.</dd>");
        sb.Append("<dt>Introsort</dt><dd>Гібридний алгоритм сортування у <code>Array.Sort</code>: QuickSort із " +
                  "перемиканням на HeapSort при глибині 2·log n і на InsertionSort при сегменті ≤16.</dd>");
        sb.Append("<dt>Blittable</dt><dd>Тип, що має однакове представлення в керованій і некерованій пам'яті — " +
                  "копіюється напряму через <code>Buffer.MemoryCopy</code> без серіалізації.</dd>");
        sb.Append("<dt>Red-black tree</dt><dd>Самобалансоване BST з фарбуванням вузлів у червоне/чорне; гарантує " +
                  "висоту O(log n). Реалізація <code>SortedDictionary</code> в .NET.</dd>");
        sb.Append("<dt>Hybrid log</dt><dd>Структура зберігання у FASTER: гібрид кешу в RAM та append-only журналу на диску.</dd>");
        sb.Append("</dl>");
    }
}
