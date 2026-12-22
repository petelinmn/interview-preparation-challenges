namespace Tasks.Task90_ModernSyntax;

// ============================================================================
// Задача 90: Современный синтаксис C# (12–14)
// ============================================================================
//
// Ознакомительная задача: возможности, которые встречаются в свежем коде и
// о которых любят спрашивать. Используй именно их, а не «старые» аналоги.
//
// 1. Order — класс с ПЕРВИЧНЫМ КОНСТРУКТОРОМ (primary constructor):
//    `public sealed class Order(int id, IEnumerable<string> items)`.
//    • Id — id;  • Items — копия items (IReadOnlyList<string>, изменение
//      исходной коллекции после создания заказа на заказ не влияет);
//    • Count — число позиций. items == null -> ArgumentNullException.
//
// 2. UserProfile — record с required и init:
//    • Name — required init (обязательное свойство, задаётся при создании);
//    • Age — init, по умолчанию 0;
//    • Rename(newName) — НОВЫЙ профиль с другим именем (выражение with).
//
// 3. Spread — коллекции, диапазоны и индексы:
//    • Merge(a, b) — один массив из a и b через ВЫРАЖЕНИЕ КОЛЛЕКЦИИ со spread
//      ([..a, ..b]);
//    • Middle(a) — без первого и последнего элементов (диапазон [1..^1]);
//      для длины < 3 — пустой массив;
//    • LastN(a, n) — последние n элементов (индекс «с конца» ^n); если n
//      больше длины, весь массив; n < 0 -> ArgumentOutOfRangeException.
//
// Подумай, прежде чем писать:
//   • Параметры первичного конструктора — это поля? Когда компилятор создаёт
//     для них поле, а когда нет? Они изменяемые?
//   • Что гарантирует required: компилятор или среда выполнения?
//   • Чем init отличается от set и от readonly-поля?
//   • Какой тип у выражения a[1..^1]? Сколько памяти оно выделяет?
//
// Проверка:  dotnet test --filter "FullyQualifiedName~Task90_"
// ============================================================================

public sealed class Order(int id, IEnumerable<string> items)
{
    public int Id => throw new NotImplementedException();

    public IReadOnlyList<string> Items => throw new NotImplementedException();

    public int Count => throw new NotImplementedException();
}

public sealed record UserProfile
{
    // Сейчас это обычные свойства с set, чтобы заготовка компилировалась.
    // Сделай Name — required + init, а Age — init.
    public string Name { get; set; } = "";

    public int Age { get; set; }

    public UserProfile Rename(string newName) => throw new NotImplementedException();
}

public static class Spread
{
    public static int[] Merge(int[] a, int[] b) => throw new NotImplementedException();

    public static int[] Middle(int[] values) => throw new NotImplementedException();

    public static int[] LastN(int[] values, int n) => throw new NotImplementedException();
}
