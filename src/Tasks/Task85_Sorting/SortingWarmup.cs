namespace Tasks.Task85_Sorting;

// ============================================================================
// Задача 85: Сортировка: устойчивость, компараторы, null
// ============================================================================
//
// Ознакомительная задача: сортировка — это не только «вызвать Sort()».
//
// 1. SortingWarmup.ByLastThenFirst(people)
//    Возвращает НОВЫЙ список: по фамилии, затем по имени (оба без учёта
//    регистра, ordinal), затем по возрасту по УБЫВАНИЮ. Равные по всем
//    трём ключам остаются в исходном порядке. Исходная коллекция не
//    меняется.
//
// 2. SortingWarmup.StableSort(list, comparison)
//    Сортирует список НА МЕСТЕ и УСТОЙЧИВО: элементы, которые сравнение
//    считает равными, сохраняют исходный относительный порядок.
//    (List<T>.Sort() неустойчив: для списков длиннее ~16 элементов он
//    может переставить равные.)
//
// 3. LengthThenAlphaComparer : IComparer<string?>
//    null меньше любой строки (два null равны); дальше короткие строки
//    раньше длинных; строки одной длины — по порядковому (ordinal)
//    сравнению.
//
// Подумай, прежде чем писать:
//   • Что такое устойчивая сортировка и когда она важна («сначала по дате,
//     потом по статусу»)?
//   • Какие из OrderBy и List.Sort устойчивы?
//   • Что такое согласованный компаратор и почему Compare возвращает не
//     только -1/0/1 и нельзя возвращать a - b для int? (переполнение)
//   • Чем StringComparison.Ordinal отличается от CurrentCulture?
//
// Проверка:  dotnet test --filter "FullyQualifiedName~Task85_"
// ============================================================================

public sealed record Person(string First, string Last, int Age);

public static class SortingWarmup
{
    public static IReadOnlyList<Person> ByLastThenFirst(IEnumerable<Person> people) =>
        throw new NotImplementedException();

    public static void StableSort<T>(List<T> list, Comparison<T> comparison) =>
        throw new NotImplementedException();
}

public sealed class LengthThenAlphaComparer : IComparer<string?>
{
    public int Compare(string? x, string? y) => throw new NotImplementedException();
}
