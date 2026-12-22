namespace Tasks.Task19_CircuitBreaker;

// ============================================================================
// Задача 19: Circuit Breaker (предохранитель)
// ============================================================================
//
// Контекст. Внешний сервис лежит, а мы продолжаем слать ему запросы и ждать
// таймаутов. Предохранитель после серии ошибок "размыкается" и отвечает
// отказом сразу, а через некоторое время пробует снова.
//
// Требования:
//   1. Closed: вызовы проходят. failureThreshold ошибок ПОДРЯД -> Open.
//      Успех обнуляет счётчик. Ошибка — любое исключение из action, оно
//      летит вызывающему как есть.
//   2. Open: action не вызывается, бросается CircuitOpenException.
//   3. Через openDuration после размыкания -> HalfOpen: пропускается ОДИН
//      пробный вызов, остальные, пока он идёт, получают CircuitOpenException.
//   4. Успех пробного -> Closed (счётчик с нуля); ошибка -> снова Open,
//      отсчёт openDuration заново.
//   5. Результат вызова, начатого ДО последней смены состояния, на состояние
//      не влияет (долгий старый запрос не должен замкнуть предохранитель).
//   6. Класс потокобезопасен, action выполняется вне lock.
//   7. failureThreshold < 1 или openDuration <= 0 -> ArgumentOutOfRangeException;
//      action / timeProvider == null -> ArgumentNullException.
//
// Время берём только из TimeProvider (GetTimestamp / GetElapsedTime).
//
// Подумай, прежде чем писать:
//   • Нужен ли таймер, чтобы перейти из Open в HalfOpen?
//   • Что будет, если 100 потоков одновременно увидят HalfOpen?
//   • Как понять, что вызов "устарел"?
//
// Проверка:  dotnet test --filter "FullyQualifiedName~Task19"
//
// Подсказки, если застрянешь (читай по одной):
//   1. Три шага: под lock решить, можно ли вызывать; вне lock вызвать;
//      под lock учесть результат.
//   2. Заведи номер "эпохи", который растёт при каждой смене состояния.
// ============================================================================

public enum CircuitState
{
    Closed,
    Open,
    HalfOpen,
}

public sealed class CircuitOpenException() : Exception("Circuit is open.");

public sealed class CircuitBreaker
{
    public CircuitBreaker(int failureThreshold, TimeSpan openDuration, TimeProvider timeProvider)
    {
        throw new NotImplementedException();
    }

    public CircuitState State => throw new NotImplementedException();

    public Task<T> ExecuteAsync<T>(Func<Task<T>> action)
    {
        throw new NotImplementedException();
    }
}
