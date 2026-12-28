namespace Tasks.Task165_TreeCodec.Solution;

// Прямой обход (корень, левое, правое) с меткой "#" на месте пустых детей
// однозначно задаёт дерево: второй обход не нужен. O(n) в обе стороны.
// Рекурсия здесь ограничена высотой дерева; для очень глубоких нужен стек.

public sealed record Node(int Value, Node? Left = null, Node? Right = null);

public static class TreeCodec
{
    public static string Serialize(Node? root)
    {
        var parts = new List<string>();
        Write(root);
        return string.Join(' ', parts);

        void Write(Node? node)
        {
            if (node is null)
            {
                parts.Add("#");
                return;
            }

            parts.Add(node.Value.ToString(System.Globalization.CultureInfo.InvariantCulture));
            Write(node.Left);
            Write(node.Right);
        }
    }

    public static Node? Deserialize(string text)
    {
        var parts = text.Split(' ');
        var index = 0;
        var root = Read();
        return index == parts.Length ? root : throw new FormatException("Лишние данные");

        Node? Read()
        {
            if (index >= parts.Length) throw new FormatException("Строка оборвана");
            var part = parts[index++];
            if (part == "#") return null;
            var value = int.Parse(part, System.Globalization.CultureInfo.InvariantCulture);
            var left = Read();
            return new Node(value, left, Read());
        }
    }
}
