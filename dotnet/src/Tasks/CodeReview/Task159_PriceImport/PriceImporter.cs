using System.Globalization;

namespace Tasks.CodeReview.Task159_PriceImport;

// ============================================================================
// Задача 159 (code review): импорт прайс-листа
// ============================================================================
//
// Строки вида "артикул;цена". Файл приходит от поставщика.
//
// Что должен делать класс:
//   • ImportAsync сохраняет каждую корректную строку и возвращает номера
//     (с 1) некорректных. Цена — число с точкой, не отрицательное.
//   • Пустые строки пропускаются.
//   • Источник строк закрывается всегда, в том числе при ошибке.
//   • Ошибка хранилища и отмена пробрасываются наружу (не считаются плохой
//     строкой), стек исходного исключения сохраняется.
//
// Проверка:  dotnet test --filter "FullyQualifiedName~Task159_"
// ============================================================================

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
        var bad = new List<int>();
        var number = 0;

        while (source.ReadLine() is { } line)
        {
            number++;
            try
            {
                var parts = line.Split(';');
                await store.SaveAsync(parts[0], decimal.Parse(parts[1], CultureInfo.InvariantCulture), cancellationToken);
            }
            catch (FormatException)
            {
                bad.Add(number);
            }
            catch (IndexOutOfRangeException)
            {
                bad.Add(number);
            }
            catch (Exception ex)
            {
                if (ex is OperationCanceledException)
                    return bad;
                throw ex;
            }
        }

        source.Dispose();
        return bad;
    }
}
