namespace Tasks.Task88_NullableValues;

// ============================================================================
// Задача 88: Nullable<T> (int?, bool?) и «поднятые» операторы
// ============================================================================
//
// Ознакомительная задача: nullable значимые типы ведут себя не как
// ссылочные: у них своя логика сравнений и трёхзначная логика.
//
// 1. Sum(values)      — сумма IEnumerable<int?>, null пропускаются (пусто -> 0).
// 2. Max(a, b)        — максимум, где null означает «нет значения»:
//                       Max(null, 3) == 3, Max(null, null) == null.
// 3. ParseOrNull(s)   — int.TryParse в инвариантной культуре; null для
//                       null, пустой строки и нечисла.
// 4. AllTrue(values)  — трёхзначное «И»: есть false -> false; иначе есть
//                       null -> null; иначе true. Пустая последовательность
//                       -> true.
// 5. CompareNullsFirst(a, b) — null считается меньше любого числа; два
//                       null равны. Результат: отрицательное, 0, положительное.
//
// 6. LiftedQuiz: предскажи БЕЗ запуска кода 7 значений из Actual()
//    и впиши их в Expected().
//
// Подумай, прежде чем писать:
//   • Что такое Nullable<T>: struct с флагом HasValue и значением Value?
//   • Что даёт `null < 1`, `null >= null`, `null == null`, `null + 1`?
//   • Почему `bool?` имеет не два, а три состояния и как работают & и |?
//   • Что бросит `int? x = null; int y = x.Value;`? А `(int)x`?
//
// Проверка:  dotnet test --filter "FullyQualifiedName~Task88_"
// ============================================================================

public static class NullableValues
{
    public static int Sum(IEnumerable<int?> values) => throw new NotImplementedException();

    public static int? Max(int? a, int? b) => throw new NotImplementedException();

    public static int? ParseOrNull(string? text) => throw new NotImplementedException();

    public static bool? AllTrue(IEnumerable<bool?> values) => throw new NotImplementedException();

    public static int CompareNullsFirst(int? a, int? b) => throw new NotImplementedException();
}

public static class LiftedQuiz
{
    // Реальные результаты. Их менять не нужно.
    public static bool[] Actual()
    {
        int? none = null;
        int? other = null;
        bool? unknown = null;

        return
        [
            none == null,                 // 1
            none < 1,                     // 2
            none >= other,                // 3
            none == other,                // 4
            none + 1 == null,             // 5
            (unknown | true) == true,     // 6
            (unknown & true) == false,    // 7
        ];
    }

    // Твои предсказания: 7 значений в порядке пунктов 1-7.
    public static bool[] Expected() => throw new NotImplementedException();
}
