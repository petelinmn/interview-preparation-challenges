using System.Globalization;

namespace Tasks.CodeReview.Task159_PriceImport.Solution;

// Замечания к исходному коду:
//   1. Dispose только на успешном пути: нужен using.
//   2. throw ex стирает стек; повторный проброс — это throw.
//   3. Отмена превращается в «успешный» частичный результат.
//   4. Исключения как способ проверки формата: есть TryParse. Кроме того,
//      catch (FormatException) поймал бы и FormatException из хранилища.
//   5. Отрицательная цена и лишние колонки принимаются; пустая строка
//      считается ошибкой.

public interface ILineSource : IDisposable
{
    string? ReadLine();
}

public interface IPriceStore
{
    Task SaveAsync(string sku, decimal price, CancellationToken cancellationToken);
}

public sealed class PriceImporter(IPriceStore store)
{
    public async Task<IReadOnlyList<int>> ImportAsync(ILineSource source, CancellationToken cancellationToken = default)
    {
        using var _ = source;
        var bad = new List<int>();
        var number = 0;

        while (source.ReadLine() is { } line)
        {
            number++;
            cancellationToken.ThrowIfCancellationRequested();
            if (string.IsNullOrWhiteSpace(line)) continue;

            if (line.Split(';') is [var sku, var text]
                && sku.Length > 0
                && decimal.TryParse(text, NumberStyles.AllowDecimalPoint | NumberStyles.AllowLeadingSign,
                    CultureInfo.InvariantCulture, out var price)
                && price >= 0)
            {
                await store.SaveAsync(sku, price, cancellationToken);
            }
            else
            {
                bad.Add(number);
            }
        }

        return bad;
    }
}
