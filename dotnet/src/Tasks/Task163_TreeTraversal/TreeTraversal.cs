namespace Tasks.Task163_TreeTraversal;

// ============================================================================
// Задача 163: обходы бинарного дерева
// ============================================================================
//
// Реализуй три обхода дерева:
//   • InOrder — симметричный (левое, корень, правое). Без рекурсии: дерево может
//     быть вырожденным (цепочка из 100 000 узлов).
//   • Levels — по уровням: список уровней, в каждом значения слева направо.
//   • Height — число уровней (пустое дерево — 0). Тоже без рекурсии.
//
// Проверка:  dotnet test --filter "FullyQualifiedName~Task163_"
// ============================================================================

public sealed record Node(int Value, Node? Left = null, Node? Right = null);

public static class TreeTraversal
{
    public static IReadOnlyList<int> InOrder(Node? root) => throw new NotImplementedException();

    public static IReadOnlyList<IReadOnlyList<int>> Levels(Node? root) => throw new NotImplementedException();

    public static int Height(Node? root) => throw new NotImplementedException();
}
