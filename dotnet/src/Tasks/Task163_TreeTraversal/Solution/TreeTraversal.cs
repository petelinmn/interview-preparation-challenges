namespace Tasks.Task163_TreeTraversal.Solution;

// Рекурсия на вырожденном дереве даёт StackOverflowException, который не
// перехватывается. Поэтому явный стек (DFS) и очередь (BFS). Всё за O(n).

public sealed record Node(int Value, Node? Left = null, Node? Right = null);

public static class TreeTraversal
{
    public static IReadOnlyList<int> InOrder(Node? root)
    {
        var result = new List<int>();
        var stack = new Stack<Node>();
        var node = root;
        while (node is not null || stack.Count > 0)
        {
            for (; node is not null; node = node.Left)
                stack.Push(node);
            node = stack.Pop();
            result.Add(node.Value);
            node = node.Right;
        }

        return result;
    }

    public static IReadOnlyList<IReadOnlyList<int>> Levels(Node? root)
    {
        var levels = new List<IReadOnlyList<int>>();
        var queue = new Queue<Node>();
        if (root is not null) queue.Enqueue(root);

        while (queue.Count > 0)
        {
            var level = new int[queue.Count];
            for (var i = 0; i < level.Length; i++)
            {
                var node = queue.Dequeue();
                level[i] = node.Value;
                if (node.Left is not null) queue.Enqueue(node.Left);
                if (node.Right is not null) queue.Enqueue(node.Right);
            }

            levels.Add(level);
        }

        return levels;
    }

    public static int Height(Node? root) => Levels(root).Count;
}
