namespace Tasks.Task90_ModernSyntax.Solution;

// ============================================================================
// РЕШЕНИЕ задачи 90. Не подглядывай, пока не попробуешь сам :)
// ============================================================================
//
// Первичный конструктор (C# 12) для class и struct:
//   • параметры видны во всём теле класса; НЕ являются полями или свойствами
//     (в record они ещё и становятся свойствами, а в class нет);
//   • компилятор создаёт скрытое поле, только если параметр используется
//     вне инициализаторов/конструкторов (здесь `id` в Id => id);
//   • параметры ИЗМЕНЯЕМЫ (можно `id++`), поэтому для неизменяемости
//     копируем значение в readonly-поле/свойство-инициализатор;
//   • проверку аргументов пишем в инициализаторе:
//     `Items { get; } = items.ToList()`; передача null даст NullReferenceException/
//     ArgumentNullException (мы бросаем ArgumentNullException явно).
//
// required (C# 11): компилятор не даст создать объект, не задав свойство.
// Это ПРОВЕРКА НА ЭТАПЕ КОМПИЛЯЦИИ (метаданные RequiredMemberAttribute), а не
// времени выполнения: через рефлексию или десериализацию её можно обойти.
//
// init: свойство можно задать только в инициализаторе объекта, в with или
// в конструкторе. После этого оно неизменяемо. Это не то же, что поле
// readonly: init можно использовать с автосвойствами и в записях.
//
// record + with: with создаёт КОПИЮ и задаёт указанные init-свойства.
// Копия поверхностная (shallow): вложенные ссылочные объекты общие.
//
// Выражения коллекций (C# 12): [1, 2, ..other] создаёт массив, список, span и
// т. д. по ожидаемому типу; `..x` вставляет все элементы x (spread).
//
// Индексы и диапазоны (C# 8): ^1 — последний элемент, ^n — n-й с конца,
// a[1..^1] — «от 1-го до предпоследнего включительно». Для массивов диапазон
// создаёт КОПИЮ (RuntimeHelpers.GetSubArray); для string — новую строку;
// а у Span<T> и ReadOnlySpan<T> срез без копирования.
// ============================================================================

public sealed class Order(int id, IEnumerable<string> items)
{
    public int Id => id;

    public IReadOnlyList<string> Items { get; } =
        items is null ? throw new ArgumentNullException(nameof(items)) : items.ToList();

    public int Count => Items.Count;
}

public sealed record UserProfile
{
    public required string Name { get; init; }

    public int Age { get; init; }

    public UserProfile Rename(string newName) => this with { Name = newName };
}

public static class Spread
{
    public static int[] Merge(int[] a, int[] b) => [.. a, .. b];

    public static int[] Middle(int[] values) => values.Length < 3 ? [] : values[1..^1];

    public static int[] LastN(int[] values, int n)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(n);

        return values[^Math.Min(n, values.Length)..];
    }
}
