namespace Tasks.Task164_SearchTree;

// ============================================================================
// Задача 164: двоичное дерево поиска
// ============================================================================
//
//   • IsValid — является ли дерево BST: всё левое поддерево строго меньше узла,
//     всё правое — строго больше.
//   • KthSmallest(root, k) — k-й по возрастанию (k с 1); k вне дерева ->
//     ArgumentOutOfRangeException. Не обходи всё дерево без нужды.
//   • LowestCommonAncestor(root, a, b) — значение общего предка двух значений,
//     которые точно есть в BST. За O(высоты).
//
// Проверка:  dotnet test --filter "FullyQualifiedName~Task164_"
// ============================================================================

public sealed record Node(int Value, Node? Left = null, Node? Right = null);

public static class SearchTree
{
    public static bool IsValid(Node? root) => throw new NotImplementedException();

    public static int KthSmallest(Node? root, int k) => throw new NotImplementedException();

    public static int LowestCommonAncestor(Node root, int a, int b) => throw new NotImplementedException();
}
