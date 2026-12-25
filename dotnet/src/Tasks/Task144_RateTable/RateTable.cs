namespace Tasks.Task144_RateTable;

// ============================================================================
// Задача 144: таблица ставок на SortedList (поиск «не больше»)
// ============================================================================
//
// Контекст. Налоговые ступени: с суммы 0 ставка 10%, с 10 000 — 20%,
// с 50 000 — 30%. Ставка для суммы — это ставка ПОСЛЕДНЕЙ ступени, начало
// которой не больше суммы (в терминах деревьев — «floor»).
//
// Требования:
//   1. new RateTable(steps) — steps: пары (From, Rate) в произвольном порядке.
//      Пусто -> ArgumentException; два раза один From -> ArgumentException;
//      Rate вне [0, 1] -> ArgumentOutOfRangeException.
//   2. RateFor(amount) — ставка ступени с наибольшим From <= amount.
//      amount меньше первого From -> ArgumentOutOfRangeException.
//   3. ProgressiveTax(amount) — налог по ступеням: каждая ступень облагает
//      только ту часть суммы, что попала в неё. Для ступеней (0; 10%),
//      (10 000; 20%), (50 000; 30%) и суммы 60 000: 1 000 + 8 000 + 3 000.
//      amount меньше первого From -> ArgumentOutOfRangeException.
//   4. Поиск ступени — бинарный (O(log n)), а не перебор.
//
// Подумай, прежде чем писать:
//   • У SortedList есть IndexOfKey, но он ищет ТОЧНОЕ совпадение. Как найти
//      ближайший ключ слева? (Бинарный поиск по списку Keys.)
//   • Чем SortedList отличается от SortedDictionary? (Массивы и индексы
//     против дерева: быстрее чтение по индексу, медленнее вставка в середину.)
//   • Почему для денег выбран decimal, а не double?
//
// Проверка:  dotnet test --filter "FullyQualifiedName~Task144_"
// ============================================================================

public sealed class RateTable
{
    public RateTable(IEnumerable<(decimal From, decimal Rate)> steps) => throw new NotImplementedException();

    public decimal RateFor(decimal amount) => throw new NotImplementedException();

    public decimal ProgressiveTax(decimal amount) => throw new NotImplementedException();
}
