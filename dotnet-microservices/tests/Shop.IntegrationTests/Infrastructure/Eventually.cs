namespace Shop.IntegrationTests.Infrastructure;

public static class Eventually
{
    /// <summary>Ждёт, пока условие станет истинным (асинхронные системы не отвечают мгновенно). Вместо Sleep.</summary>
    public static async Task<T> WaitAsync<T>(Func<Task<T?>> probe, string what, int timeoutSeconds = 30) where T : class
    {
        var deadline = DateTime.UtcNow.AddSeconds(timeoutSeconds);
        Exception? last = null;
        while (DateTime.UtcNow < deadline)
        {
            try
            {
                if (await probe() is { } value)
                    return value;
            }
            catch (Exception e)
            {
                last = e;
            }

            await Task.Delay(100);
        }

        throw new TimeoutException($"Не дождались: {what} за {timeoutSeconds} с" + (last is null ? "" : $" (последняя ошибка: {last.Message})"));
    }

    public static async Task ConditionAsync(Func<Task<bool>> condition, string what, int timeoutSeconds = 30) =>
        await WaitAsync<object>(async () => await condition() ? new object() : null, what, timeoutSeconds);
}
