namespace WebTasks.Task173_Middleware.Solution;

// Порядок важен: обработчик ошибок должен оборачивать всё, что идёт после него.
// Заголовок ставим до вызова next: после начала ответа менять заголовки нельзя.
// В .NET 8+ для ошибок есть IExceptionHandler; здесь руками, чтобы видеть механику.

public sealed class NotFoundException(string message) : Exception(message);

public static class RequestMiddleware
{
    private const string Header = "X-Correlation-Id";

    public static void UseRequestHandling(this IApplicationBuilder app) => app.Use(async (context, next) =>
    {
        var id = context.Request.Headers[Header].FirstOrDefault();
        context.TraceIdentifier = string.IsNullOrWhiteSpace(id) ? Guid.NewGuid().ToString("N") : id;
        context.Response.Headers[Header] = context.TraceIdentifier;

        try
        {
            await next(context);
        }
        catch (Exception exception) when (!context.Response.HasStarted)
        {
            var (status, title) = exception switch
            {
                NotFoundException => (404, exception.Message),
                ArgumentException => (400, exception.Message),
                _ => (500, "Внутренняя ошибка"),
            };
            await Results.Problem(title: title, statusCode: status).ExecuteAsync(context);
        }
    });
}
