namespace Tasks.InterviewTasks.Task121_TokenRefresh.Solution;

// ============================================================================
// РЕШЕНИЕ задачи 121. Не подглядывай, пока не попробуешь сам :)
// ============================================================================
//
// Вопросы интервьюеру:
//   • Известен ли срок жизни токена (expires_in)? Тогда лучше обновлять
//     заранее, за минуту до истечения, и 401 станет редкостью.
//   • Есть ли refresh-токен, и одноразовый ли он? Если одноразовый,
//     два параллельных обновления — уже ошибка: второе получит
//     invalid_grant. Это ещё одна причина делать обновление общим.
//   • Сколько параллельных запросов бывает?
//
// Лавина. Токен истёк — 50 запросов одновременно получили 401.
// Наивный код вызовет Refresh 50 раз. Сервер авторизации может
// ограничить частоту, одноразовый refresh-токен сгорит на первом вызове.
//
// Решение: под lock хранится текущий токен и задача текущего обновления.
// GetFreshTokenAsync(stale) — «дай токен вместо вот этого»:
//   • если текущий токен уже не равен stale — его кто-то обновил,
//     возвращаем текущий без Refresh (требование 6);
//   • если обновление уже идёт — присоединяемся к нему;
//   • иначе запускаем обновление.
//
// Сравнение со stale-токеном важно. Без него запрос, который получил 401
// чуть позже остальных, запустил бы второе обновление, хотя новый токен
// уже есть.
//
// Ловушка синхронного завершения. RefreshCoreAsync по окончании пишет
// под lock: _token = новый, _refresh = null. Если Refresh вернул готовую
// задачу, весь RefreshCoreAsync выполнится синхронно прямо внутри нашего
// lock (lock в .NET реентерабельный, так что дедлока не будет): поле
// _refresh обнулится, а затем строкой ниже мы присвоим ему уже
// завершённую задачу. Она застрянет в поле навсегда, и все следующие 401
// будут получать старый результат. await Task.Yield() в начале
// гарантирует, что тело выполнится позже, когда присваивание уже
// произошло.
//
// Отмена. Обновление нужно всем, поэтому идёт с CancellationToken.None.
// Каждый вызывающий ждёт его через WaitAsync(свой токен): отменивший
// уходит сразу, остальные продолжают ждать. Это тот же приём, что в
// задачах 99 и 108.
//
// Ошибка обновления не кэшируется: в catch поле _refresh обнуляется,
// и следующий 401 запустит новое обновление. Все, кто ждал упавшее
// обновление, получат его исключение через await.
//
// Что обычно спрашивают дальше:
//   • Упреждающее обновление по expires_in.
//   • Готовое место для этой логики — DelegatingHandler в HttpClient.
//   • Что делать, если Refresh вернул 400 invalid_grant: разлогинить
//     пользователя, а не повторять бесконечно.
// ============================================================================

public sealed record ApiResponse(int StatusCode, string Body);

public interface IApiTransport
{
    Task<ApiResponse> Send(string path, string accessToken, CancellationToken cancellationToken);
}

public interface ITokenProvider
{
    Task<string> Refresh(CancellationToken cancellationToken);
}

public class AuthenticatedClient
{
    private readonly IApiTransport _transport;
    private readonly ITokenProvider _tokens;
    private readonly object _sync = new();
    private string? _token;
    private Task<string>? _refresh;

    public AuthenticatedClient(IApiTransport transport, ITokenProvider tokens, string? initialToken = null)
    {
        ArgumentNullException.ThrowIfNull(transport);
        ArgumentNullException.ThrowIfNull(tokens);

        _transport = transport;
        _tokens = tokens;
        _token = initialToken;
    }

    public async Task<ApiResponse> SendAsync(string path, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);

        string? token;
        lock (_sync) token = _token;
        token ??= await GetFreshTokenAsync(null, cancellationToken);

        var response = await _transport.Send(path, token, cancellationToken);
        if (response.StatusCode != 401)
            return response;

        var fresh = await GetFreshTokenAsync(token, cancellationToken);
        return await _transport.Send(path, fresh, cancellationToken);
    }

    /// <summary>Возвращает токен новее, чем <paramref name="stale"/>, обновляя его при необходимости.</summary>
    private Task<string> GetFreshTokenAsync(string? stale, CancellationToken cancellationToken)
    {
        Task<string> refresh;
        lock (_sync)
        {
            if (_token is not null && _token != stale)
                return Task.FromResult(_token);

            refresh = _refresh ??= RefreshCoreAsync();
        }

        return refresh.WaitAsync(cancellationToken);
    }

    private async Task<string> RefreshCoreAsync()
    {
        // Не даём телу выполниться синхронно внутри lock. См. разбор выше.
        await Task.Yield();

        try
        {
            var token = await _tokens.Refresh(CancellationToken.None);
            lock (_sync)
            {
                _token = token;
                _refresh = null;
            }
            return token;
        }
        catch
        {
            lock (_sync) _refresh = null;
            throw;
        }
    }
}
