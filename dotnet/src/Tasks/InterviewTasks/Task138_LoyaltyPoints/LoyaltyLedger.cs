namespace Tasks.InterviewTasks.Task138_LoyaltyPoints;

// ============================================================================
// Задача 138: баллы лояльности со сроком действия
// ============================================================================
//
// Контекст. За покупки пользователям начисляются баллы. Баллы сгорают через
// год после начисления. Тратить можно только живые баллы. Сервис в памяти,
// вызывается из многих потоков.
//
// Требования:
//   1. Earn(userId, points) начисляет партию баллов. Партия действует
//      LifetimeDays дней: ExpiresAt = «сейчас» + срок. В момент ExpiresAt
//      и позже партия уже мертва (сейчас >= ExpiresAt). points <= 0 ->
//      ArgumentOutOfRangeException.
//   2. Balance(userId) — сумма живых партий. Неизвестный пользователь — 0.
//   3. TrySpend(userId, points) списывает баллы, если живых хватает, и
//      возвращает true. Если не хватает — false, и ничего не меняется
//      (частичного списания нет). points <= 0 ->
//      ArgumentOutOfRangeException.
//   4. Списание идёт сначала из партий, которые сгорят раньше. Партия
//      может быть списана частично.
//   5. ExpiringWithin(userId, window) — сколько живых баллов сгорит не
//      позже чем через window от сейчас (включительно по границе:
//      ExpiresAt <= сейчас + window). window < 0 ->
//      ArgumentOutOfRangeException.
//   6. Мёртвые партии не копятся в памяти: любой вызов выкидывает мёртвые
//      партии пользователя, а пользователь без партий не хранится
//      (TrackedUsers).
//   7. Все методы потокобезопасны. Два одновременных TrySpend не могут
//      потратить одни и те же баллы дважды.
//
// Подумай, прежде чем писать:
//   • Какие вопросы задать интервьюеру? (Возврат баллов при отмене заказа?
//     История операций? Баллы за возврат — с новым сроком или старым?)
//   • Почему «проверить баланс, потом списать» — две отдельные операции —
//     ошибка при нескольких потоках?
//   • Почему списывают сначала самые старые партии?
//
// Проверка:  dotnet test --filter "FullyQualifiedName~Task138_"
//
// Подсказки, если застрянешь (читай по одной):
//   1. Dictionary<long, List<Lot>>, партии добавляются в порядке времени.
//   2. Один lock на всё. Сначала очистка мёртвых, потом работа.
// ============================================================================

public class LoyaltyLedger
{
    public const int LifetimeDays = 365;

    public LoyaltyLedger(TimeProvider timeProvider)
    {
        throw new NotImplementedException();
    }

    public int TrackedUsers => throw new NotImplementedException();

    public void Earn(long userId, int points)
    {
        throw new NotImplementedException();
    }

    public int Balance(long userId)
    {
        throw new NotImplementedException();
    }

    public bool TrySpend(long userId, int points)
    {
        throw new NotImplementedException();
    }

    public int ExpiringWithin(long userId, TimeSpan window)
    {
        throw new NotImplementedException();
    }
}
