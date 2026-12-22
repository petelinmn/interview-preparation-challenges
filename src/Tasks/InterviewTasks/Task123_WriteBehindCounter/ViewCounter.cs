namespace Tasks.InterviewTasks.Task123_WriteBehindCounter;

// ============================================================================
// Задача 123: счётчик просмотров с отложенной записью (write-behind)
// ============================================================================
//
// Контекст. Каждое открытие страницы товара увеличивает счётчик просмотров.
// Это тысячи событий в секунду. Писать в базу на каждое событие — база
// ляжет. Поэтому счётчики копятся в памяти, а в базу время от времени
// уходит одна пачка: «товару 17 прибавить 340, товару 42 прибавить 12».
//
// Требования:
//   1. Increment(key) — синхронный, потокобезопасный и дешёвый: никогда
//      не ждёт базу. key пустой -> ArgumentException.
//   2. FlushAsync() забирает накопленное и отправляет одной пачкой
//      в ICounterStore.AddBatch. Если ничего не накоплено — AddBatch
//      не вызывается.
//   3. Инкременты, сделанные во время отправки, не теряются: они уйдут
//      следующей пачкой. Пачка, переданная в AddBatch, после передачи
//      не меняется.
//   4. AddBatch упал -> его дельты возвращаются в накопленное (складываясь
//      с новыми), исключение пробрасывается. Ни один инкремент
//      не теряется и не считается дважды.
//   5. Одновременно идёт не больше одной отправки. Второй FlushAsync
//      ждёт первый, а потом отправляет то, что накопилось.
//   6. Когда число разных накопленных ключей достигает maxPendingKeys,
//      Increment запускает отправку в фоне и сразу возвращается. Пока
//      фоновая отправка запущена, новые не запускаются. Ошибка фоновой
//      отправки не теряет данные (п.4) и не остаётся ненаблюдаемой.
//   7. DisposeAsync делает последнюю отправку и пробрасывает её ошибку.
//      После начала DisposeAsync Increment бросает ObjectDisposedException.
//      Повторный DisposeAsync ничего не делает.
//   8. PendingKeys — сколько разных ключей сейчас накоплено.
//   9. Конструктор: store null -> ArgumentNullException,
//      maxPendingKeys < 1 -> ArgumentOutOfRangeException.
//
// Подумай, прежде чем писать:
//   • Какие вопросы задать интервьюеру? (Сколько данных можно потерять
//     при падении процесса? Серверов несколько? Нужна ли точность?)
//   • Как забрать накопленное так, чтобы параллельный Increment
//     не потерялся «между чтением и очисткой»?
//   • Почему фоновую отправку нельзя запускать прямо в потоке Increment?
//   • Что, если база упала надолго — сколько памяти съест счётчик?
//
// Проверка:  dotnet test --filter "FullyQualifiedName~Task123"
//
// Подсказки, если застрянешь (читай по одной):
//   1. Под lock подмени словарь целиком: старый уходит в отправку,
//      новый пустой принимает инкременты.
//   2. SemaphoreSlim(1, 1) на отправку — её ждут асинхронно.
//   3. Фоновая отправка: Task.Run(...) с try/catch внутри и флаг
//      «уже запущена» под тем же lock.
// ============================================================================

public interface ICounterStore
{
    Task AddBatch(IReadOnlyDictionary<string, long> deltas, CancellationToken cancellationToken);
}

public class ViewCounter : IAsyncDisposable
{
    public ViewCounter(ICounterStore store, int maxPendingKeys = 1000)
    {
        throw new NotImplementedException();
    }

    public int PendingKeys => throw new NotImplementedException();

    public void Increment(string key)
    {
        throw new NotImplementedException();
    }

    public Task FlushAsync(CancellationToken cancellationToken = default)
    {
        throw new NotImplementedException();
    }

    public ValueTask DisposeAsync()
    {
        throw new NotImplementedException();
    }
}
