namespace WebTasks.Task173_Middleware;

// ============================================================================
// Задача 173: middleware: correlation id и ошибки
// ============================================================================
//
// UseRequestHandling(app) подключает обработку для всех следующих эндпоинтов:
//   • Заголовок X-Correlation-Id ответа равен такому же заголовку запроса,
//     а если его нет — новый непустой идентификатор. Заголовок есть и в ответах
//     с ошибкой. Он же доступен эндпоинту как HttpContext.TraceIdentifier.
//   • NotFoundException -> 404, ArgumentException -> 400, остальное -> 500.
//     Тело — ProblemDetails (application/problem+json) с полем title.
//   • При 500 текст исключения клиенту не отдаётся.
//
// Проверка:  dotnet test tests/WebTasks.Tests --filter "FullyQualifiedName~Task173_"
// ============================================================================

public sealed class NotFoundException(string message) : Exception(message);

public static class RequestMiddleware
{
    public static void UseRequestHandling(this IApplicationBuilder app) => throw new NotImplementedException();
}
