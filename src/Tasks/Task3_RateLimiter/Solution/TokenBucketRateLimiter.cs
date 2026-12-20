namespace Tasks.Task3_RateLimiter.Solution;

// ============================================================================
// РЕШЕНИЕ задачи 3. Не подглядывай, пока не попробуешь сам :)
// ============================================================================
//
// Состояние: сколько токенов в ведре + момент последнего пересчёта.
// Пополнение ленивое: при каждом обращении считаем, сколько прошло времени,
// добавляем токены и сдвигаем "момент последнего пересчёта" на now.
//
// Почему не теряются дробные токены: остаток хранится вместе с токенами.
// Ошибочный вариант — хранить целое число токенов и сдвигать lastRefill
// только когда добавился целый токен (или, хуже, всегда) — дробь пропадает.
//
// Почему целые числа, а не double:
//   1 токен = periodTicks "единиц". За 1 тик времени добавляется
//   tokensPerPeriod единиц. Всё считается в long, точно, без накопления
//   ошибки округления. (double тоже прошёл бы тесты, но на длинной дистанции
//   0.1 + 0.1 + ... даёт дрейф, и граничные случаи "ровно 1 токен" ломаются.)
//
// Синхронизация: один короткий lock. "Пересчитать + проверить + списать" —
// одна атомарная операция над двумя полями (_units и _lastTimestamp).
// Lock-free вариант возможен (упаковать состояние в один объект и
// CAS-ить ссылку), но выигрыш копеечный, а сложность заметная.
//
// Сравнение алгоритмов (частый вопрос):
//   • fixed window   — счётчик на окно; на стыке окон пропускает 2x burst;
//   • sliding window — точнее, но надо помнить запросы/подокна;
//   • token bucket   — разрешает burst до capacity, дальше ровный rate;
//     O(1) памяти. Это то, что делает TokenBucketRateLimiter в .NET.
// ============================================================================

public sealed class TokenBucketRateLimiter
{
    private readonly int _capacity;
    private readonly long _periodTicks;      // столько единиц в одном токене
    private readonly long _tokensPerPeriod;  // столько единиц прибавляется за тик
    private readonly long _capacityUnits;
    private readonly TimeProvider _time;
    private readonly Lock _sync = new();

    private long _units;          // токены * periodTicks (с дробной частью)
    private long _lastTimestamp;  // когда последний раз пересчитывали

    public TokenBucketRateLimiter(
        int capacity,
        int tokensPerPeriod,
        TimeSpan period,
        TimeProvider? timeProvider = null)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(capacity);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(tokensPerPeriod);
        ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(period, TimeSpan.Zero);

        _capacity = capacity;
        _periodTicks = period.Ticks;
        _tokensPerPeriod = tokensPerPeriod;
        _capacityUnits = checked(capacity * _periodTicks);
        _time = timeProvider ?? TimeProvider.System;

        _units = _capacityUnits;               // в начале ведро полное
        _lastTimestamp = _time.GetTimestamp(); // монотонные часы, а не GetUtcNow (не прыгают при смене времени)
    }

    public int AvailableTokens
    {
        get
        {
            lock (_sync)
            {
                Refill();
                return (int)(_units / _periodTicks);
            }
        }
    }

    public bool TryAcquire(int permits = 1)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(permits);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(permits, _capacity);

        var required = permits * _periodTicks;

        lock (_sync)
        {
            Refill();

            if (_units < required)
                return false;  // ничего не списываем

            _units -= required;
            return true;
        }
    }

    // Вызывается под lock'ом
    private void Refill()
    {
        var now = _time.GetTimestamp();
        var elapsedTicks = _time.GetElapsedTime(_lastTimestamp, now).Ticks;
        _lastTimestamp = now;

        if (elapsedTicks <= 0)
            return;

        // Сравниваем ДО умножения: после 10 лет простоя elapsed * rate переполнит long
        var missing = _capacityUnits - _units;
        var ticksToFill = (missing + _tokensPerPeriod - 1) / _tokensPerPeriod;

        _units = elapsedTicks >= ticksToFill
            ? _capacityUnits
            : _units + elapsedTicks * _tokensPerPeriod;
    }
}
