namespace Tasks.Task166_BinarySearch;

// ============================================================================
// Задача 166: бинарный поиск границ
// ============================================================================
//
// Массив отсортирован по возрастанию, значения повторяются. Без Array.BinarySearch
// и LINQ, за O(log n):
//   • LowerBound — индекс первого элемента >= value (или Length);
//   • UpperBound — индекс первого элемента > value (или Length);
//   • Count — сколько раз встречается value.
//
// Проверка:  dotnet test --filter "FullyQualifiedName~Task166_"
// ============================================================================

public static class BinarySearch
{
    public static int LowerBound(int[] items, int value) => throw new NotImplementedException();

    public static int UpperBound(int[] items, int value) => throw new NotImplementedException();

    public static int Count(int[] items, int value) => throw new NotImplementedException();
}
