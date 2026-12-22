using System.Globalization;

namespace Tasks.InterviewTasks.Task128_CsvExport.Solution;

// ============================================================================
// РЕШЕНИЕ задачи 128. Не подглядывай, пока не попробуешь сам :)
// ============================================================================
//
// Вопросы интервьюеру:
//   • Кодировка? Excel без BOM откроет UTF-8 как ANSI и покажет кракозябры.
//     Обычно пишут UTF-8 с BOM. Это решает тот, кто создаёт writer.
//   • Разделитель? Русский Excel ждёт точку с запятой. Если файл для
//     людей — уточнить, если для системы — запятая по RFC 4180.
//   • Нужна ли сортировка, фильтр по датам, часовой пояс бухгалтерии?
//
// Культура. На сервере с ru-RU total.ToString() даст "1234,50" — запятая
// внутри числа сломает колонки. Даты тоже форматируются по-разному.
// Поэтому везде InvariantCulture и явные форматы.
//
// Экранирование (RFC 4180): поле с запятой, кавычкой или переводом строки
// берётся в кавычки, кавычки внутри удваиваются. Перевод строки внутри
// кавычек — законная часть поля, а не конец записи.
//
// CSV-инъекция. Excel считает ячейку, которая начинается с =, +, - или @,
// формулой. Имя покупателя "=HYPERLINK(""http://evil"",""click"")" станет
// ссылкой в файле бухгалтерии. Апостроф в начале заставляет Excel считать
// ячейку текстом. Это рекомендация OWASP. Числа и даты мы формируем сами,
// поэтому защищать нужно только текст от пользователей.
//
// Потоковая запись. await foreach пишет строку сразу после чтения.
// В памяти одна строка, а не сотни тысяч. Для HTTP это значит, что
// скачивание начинается сразу, а не после минуты тишины.
//
// Что обычно спрашивают дальше:
//   • Отдача из ASP.NET: писать прямо в Response.Body через StreamWriter,
//     без промежуточного файла.
//   • Готовые библиотеки: CsvHelper.
//   • Очень большие выгрузки — в фоне, с уведомлением и ссылкой.
// ============================================================================

public sealed record OrderRow(long Id, DateTimeOffset CreatedAt, string Customer, decimal Total, string? Comment);

public interface IOrderSource
{
    IAsyncEnumerable<OrderRow> GetOrders(CancellationToken cancellationToken);
}

public class OrderCsvExporter
{
    private const string NewLine = "\r\n";
    private static readonly char[] SpecialChars = [',', '"', '\r', '\n'];

    private readonly IOrderSource _source;

    public OrderCsvExporter(IOrderSource source)
    {
        ArgumentNullException.ThrowIfNull(source);
        _source = source;
    }

    public async Task<int> ExportAsync(TextWriter writer, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(writer);

        await writer.WriteAsync("Id,CreatedAt,Customer,Total,Comment" + NewLine);

        var count = 0;
        await foreach (var row in _source.GetOrders(cancellationToken).WithCancellation(cancellationToken))
        {
            var line = string.Join(',',
                row.Id.ToString(CultureInfo.InvariantCulture),
                row.CreatedAt.UtcDateTime.ToString("yyyy-MM-dd'T'HH:mm:ss'Z'", CultureInfo.InvariantCulture),
                Text(row.Customer),
                row.Total.ToString("0.00", CultureInfo.InvariantCulture),
                Text(row.Comment));

            await writer.WriteAsync(line + NewLine);
            count++;
        }

        await writer.FlushAsync(cancellationToken);
        return count;
    }

    private static string Text(string? value)
    {
        if (string.IsNullOrEmpty(value))
            return "";

        if (value[0] is '=' or '+' or '-' or '@')
            value = "'" + value;

        return value.IndexOfAny(SpecialChars) >= 0
            ? "\"" + value.Replace("\"", "\"\"") + "\""
            : value;
    }
}
