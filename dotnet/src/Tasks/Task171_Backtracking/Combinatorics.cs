namespace Tasks.Task171_Backtracking;

// ============================================================================
// Задача 171: перебор с возвратом
// ============================================================================
//
//   • Subsets — все подмножества различных чисел (порядок результата любой,
//     элементы внутри — в порядке массива).
//   • Permutations — все РАЗНЫЕ перестановки; в массиве могут быть повторы.
//   • CombinationSum — все наборы кандидатов (различные, положительные, каждый
//     можно брать несколько раз) с суммой target; без наборов-перестановок.
//   • Parentheses — все правильные скобочные последовательности из n пар.
//
// Проверка:  dotnet test --filter "FullyQualifiedName~Task171_"
// ============================================================================

public static class Combinatorics
{
    public static IReadOnlyList<int[]> Subsets(int[] items) => throw new NotImplementedException();

    public static IReadOnlyList<int[]> Permutations(int[] items) => throw new NotImplementedException();

    public static IReadOnlyList<int[]> CombinationSum(int[] candidates, int target) => throw new NotImplementedException();

    public static IReadOnlyList<string> Parentheses(int n) => throw new NotImplementedException();
}
