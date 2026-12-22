using System.Runtime.CompilerServices;

namespace Tasks.InterviewTasks.Task116_StockMerge.Solution;

// ============================================================================
// РЕШЕНИЕ задачи 116. Не подглядывай, пока не попробуешь сам :)
// ============================================================================
//
// Вопросы интервьюеру:
//   • Источников всегда два или их может быть N? Для N нужна куча
//     (PriorityQueue) — это k-way merge, задача 60.
//   • Неотсортированный источник — ошибка или «бывает»? Если бывает,
//     потоково слить его нельзя: придётся сортировать снаружи.
//   • Сравнение артикулов: с учётом регистра и культуры или побайтово?
//     Для идентификаторов почти всегда ordinal.
//
// Алгоритм — слияние двух отсортированных последовательностей:
//
//   пока есть оба: меньший отдать и продвинуть; равные — сложить,
//                  продвинуть оба
//   потом хвост того, что остался
//
// В памяти по одному текущему элементу из каждого источника. Поэтому
// работает на любых объёмах и даже на бесконечных потоках.
//
// Проверка аргументов. Тело async-итератора не выполняется до первого
// MoveNextAsync. Если проверять null внутри него, ошибка всплывёт где-то
// далеко, в месте перебора. Поэтому публичный метод — обычный: проверяет
// аргументы и возвращает вызов приватного итератора.
//
// Освобождение. await using на обоих перечислителях. Если потребитель
// сделал break, компилятор вызовет DisposeAsync нашего итератора, а тот
// выполнит блоки finally — то есть закроет оба источника. Без этого
// соединения со складами висели бы открытыми.
//
// Токен. [EnumeratorCancellation] склеивает параметр метода с токеном
// из WithCancellation: получаем оба. Токен передаётся в GetAsyncEnumerator
// каждого источника, так что отмена дойдёт до сетевых вызовов складов.
//
// Проверка порядка. Помним последний артикул каждого источника. Если
// следующий не строго больше — бросаем. Строго, потому что дубль в одном
// источнике тоже нарушение: иначе получили бы два StockItem с одним Sku.
//
// Что обычно спрашивают дальше:
//   • N источников через PriorityQueue.
//   • Параллельное чтение: пока обрабатываем элемент, следующий уже
//     читается (буфер на один элемент вперёд).
//   • Как это тестировать: источники-фейки с ручным управлением.
// ============================================================================

public sealed record StockItem(string Sku, int Quantity);

public static class StockMerger
{
    public static IAsyncEnumerable<StockItem> Merge(
        IAsyncEnumerable<StockItem> first,
        IAsyncEnumerable<StockItem> second,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(first);
        ArgumentNullException.ThrowIfNull(second);
        return MergeCore(first, second, cancellationToken);
    }

    private static async IAsyncEnumerable<StockItem> MergeCore(
        IAsyncEnumerable<StockItem> first,
        IAsyncEnumerable<StockItem> second,
        [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        await using var a = new OrderedReader(first.GetAsyncEnumerator(cancellationToken), "first");
        await using var b = new OrderedReader(second.GetAsyncEnumerator(cancellationToken), "second");

        var hasA = await a.MoveNextAsync();
        var hasB = await b.MoveNextAsync();

        while (hasA && hasB)
        {
            var cmp = string.CompareOrdinal(a.Current.Sku, b.Current.Sku);
            if (cmp < 0)
            {
                yield return a.Current;
                hasA = await a.MoveNextAsync();
            }
            else if (cmp > 0)
            {
                yield return b.Current;
                hasB = await b.MoveNextAsync();
            }
            else
            {
                yield return new StockItem(a.Current.Sku, a.Current.Quantity + b.Current.Quantity);
                hasA = await a.MoveNextAsync();
                hasB = await b.MoveNextAsync();
            }
        }

        while (hasA)
        {
            yield return a.Current;
            hasA = await a.MoveNextAsync();
        }

        while (hasB)
        {
            yield return b.Current;
            hasB = await b.MoveNextAsync();
        }
    }

    /// <summary>Перечислитель, который следит за порядком артикулов.</summary>
    private sealed class OrderedReader(IAsyncEnumerator<StockItem> inner, string name) : IAsyncDisposable
    {
        private string? _previous;

        public StockItem Current => inner.Current;

        public async ValueTask<bool> MoveNextAsync()
        {
            if (!await inner.MoveNextAsync())
                return false;

            var sku = inner.Current.Sku;
            if (_previous is not null && string.CompareOrdinal(sku, _previous) <= 0)
                throw new InvalidOperationException($"Source '{name}' is not sorted: '{sku}' after '{_previous}'.");

            _previous = sku;
            return true;
        }

        public ValueTask DisposeAsync() => inner.DisposeAsync();
    }
}
