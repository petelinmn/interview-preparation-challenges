namespace Tasks.InterviewTasks.Task128_CsvExport;

// ============================================================================
// Задача 128: выгрузка заказов в CSV
// ============================================================================
//
// Контекст. Бухгалтерия просит кнопку «Выгрузить заказы в CSV», файл потом
// откроют в Excel и загрузят в учётную систему. Заказов сотни тысяч.
// В имени покупателя и в комментарии бывает что угодно: запятые, кавычки,
// переносы строк и попытки подсунуть формулу.
//
// Требования:
//   1. ExportAsync(writer) пишет CSV в writer и возвращает число строк
//      с данными (без заголовка). writer null -> ArgumentNullException.
//   2. Первая строка — заголовок: Id,CreatedAt,Customer,Total,Comment
//   3. Строки разделяются "\r\n" (так требует RFC 4180), в том числе
//      после последней строки.
//   4. Форматы, не зависящие от культуры сервера:
//        • CreatedAt — в UTC, "yyyy-MM-ddTHH:mm:ssZ";
//        • Total — с точкой и ровно двумя знаками: 1234.50;
//        • Comment == null -> пустое поле.
//   5. Поле, где есть запятая, кавычка, \r или \n, берётся в двойные
//      кавычки, а кавычки внутри удваиваются: a"b -> "a""b".
//   6. Защита от CSV-инъекции: если текстовое поле (Customer, Comment)
//      начинается с '=', '+', '-' или '@', в начало добавляется апостроф
//      ('), затем применяется п.5.
//   7. Заказы пишутся по мере чтения из источника, без загрузки всех
//      в память. Токен передаётся в источник. Отмена ->
//      OperationCanceledException.
//   8. source null -> ArgumentNullException.
//
// Подумай, прежде чем писать:
//   • Какие вопросы задать интервьюеру? (Кодировка и BOM для Excel?
//     Разделитель — запятая или точка с запятой?)
//   • Что выведет total.ToString() на сервере с русской культурой?
//   • Что откроется в Excel, если имя покупателя "=HYPERLINK(...)"?
//   • Почему нельзя сначала собрать все строки в List?
//
// Проверка:  dotnet test --filter "FullyQualifiedName~Task128"
//
// Подсказки, если застрянешь (читай по одной):
//   1. Отдельный метод Escape(string) для текстовых полей.
//   2. CultureInfo.InvariantCulture во всех ToString.
//   3. await foreach (var row in source.GetOrders(ct).WithCancellation(ct)).
// ============================================================================

public sealed record OrderRow(long Id, DateTimeOffset CreatedAt, string Customer, decimal Total, string? Comment);

public interface IOrderSource
{
    IAsyncEnumerable<OrderRow> GetOrders(CancellationToken cancellationToken);
}

public class OrderCsvExporter
{
    public OrderCsvExporter(IOrderSource source)
    {
        throw new NotImplementedException();
    }

    public Task<int> ExportAsync(TextWriter writer, CancellationToken cancellationToken = default)
    {
        throw new NotImplementedException();
    }
}
