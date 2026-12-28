namespace Tasks.Task164_SearchTree.Solution;

// Ловушка IsValid: сравнивать узел только с детьми недостаточно, нужны границы
// от всех предков. Границы long?, чтобы не спотыкаться о int.MinValue/MaxValue.
// KthSmallest — симметричный обход с остановкой. LCA в BST — первый узел,
// значение которого лежит между a и b.

public sealed record Node(int Value, Node? Left = null, Node? Right = null);

public static class SearchTree
{
    public static bool IsValid(Node? root) => IsValid(root, null, null);

    private static bool IsValid(Node? node, int? low, int? high) =>
        node is null
        || (!(node.Value <= low) && !(node.Value >= high)
            && IsValid(node.Left, low, node.Value)
            && IsValid(node.Right, node.Value, high));

    public static int KthSmallest(Node? root, int k)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(k, 1);
        var stack = new Stack<Node>();
        var node = root;
        while (node is not null || stack.Count > 0)
        {
            for (; node is not null; node = node.Left)
                stack.Push(node);
            node = stack.Pop();
            if (--k == 0) return node.Value;
            node = node.Right;
        }

        throw new ArgumentOutOfRangeException(nameof(k));
    }

    public static int LowestCommonAncestor(Node root, int a, int b)
    {
        var node = root;
        while (true)
        {
            if (a < node.Value && b < node.Value) node = node.Left!;
            else if (a > node.Value && b > node.Value) node = node.Right!;
            else return node.Value;
        }
    }
}
