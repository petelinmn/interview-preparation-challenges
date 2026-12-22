using System.Text;

namespace Tasks.Task6_Trie.Solution;

// ============================================================================
// РЕШЕНИЕ задачи 6. Не подглядывай, пока не попробуешь сам :)
// ============================================================================
//
// Узел: дети (символ -> узел) + флаг IsWord ("здесь кончается слово").
// Флаг нужен, потому что "app" может быть и словом, и просто частью пути
// к "apple". Само слово в узле хранить не обязательно: оно восстанавливается
// по пути от корня (StringBuilder при обходе).
//
// Сложность (L — длина слова/префикса, k — сколько слов вернули):
//   Add / Contains / Remove — O(L), не зависит от размера словаря;
//   GetByPrefix             — O(L + размер обойдённой части поддерева).
//   Обход останавливается, как только набрали limit, поэтому
//   для "подсказок до 10 штук" обходится маленький кусок поддерева.
//
// Порядок: SortedDictionary отдаёт детей по возрастанию символа, а DFS
// в таком порядке (сначала сам узел, потом дети) выдаёт слова ровно
// в ordinal-лексикографическом порядке: "app" < "apple" < "apply" < "b".
//
// Альтернативы для детей:
//   • массив Node[26] — быстрее и без хэширования, но только для a–z;
//   • Dictionary<char, Node> — любой алфавит, но для обхода по порядку
//     придётся сортировать ключи каждый раз;
//   • SortedDictionary / SortedList — порядок бесплатно, вставка O(log алфавита).
//
// Remove чистит "мёртвые" ветки: иначе после удаления всех слов дерево
// продолжает занимать память, а GetByPrefix бродит по пустым веткам.
// ============================================================================

public sealed class AutocompleteTrie
{
    private sealed class Node
    {
        public readonly SortedDictionary<char, Node> Children = new();
        public bool IsWord;
    }

    private readonly Node _root = new();

    public int Count { get; private set; }

    public bool Add(string word)
    {
        ValidateWord(word);

        var node = _root;
        foreach (var ch in word)
        {
            if (!node.Children.TryGetValue(ch, out var next))
            {
                next = new Node();
                node.Children.Add(ch, next);
            }
            node = next;
        }

        if (node.IsWord)
            return false;

        node.IsWord = true;
        Count++;
        return true;
    }

    public bool Contains(string word)
    {
        ValidateWord(word);
        return Find(word) is { IsWord: true };
    }

    public bool Remove(string word)
    {
        ValidateWord(word);

        if (!RemoveRecursive(_root, word, 0))
            return false;

        Count--;
        return true;
    }

    public IReadOnlyList<string> GetByPrefix(string prefix, int limit = 10)
    {
        ArgumentNullException.ThrowIfNull(prefix);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(limit);

        var result = new List<string>();
        var start = Find(prefix);
        if (start is null)
            return result;

        Collect(start, new StringBuilder(prefix), limit, result);
        return result;
    }

    // ---------------------------------------------------------------- внутреннее

    private Node? Find(string prefix)
    {
        var node = _root;
        foreach (var ch in prefix)
        {
            if (!node.Children.TryGetValue(ch, out node))
                return null;
        }
        return node;
    }

    // DFS: сначала сам узел (короткое слово раньше длинного), потом дети по порядку.
    // Возвращает false, когда набрали limit — чтобы остановить обход.
    // (Рекурсия глубиной в длину слова — для слов это безопасно.
    // Для очень длинных ключей переписывается на явный стек.)
    private static bool Collect(Node node, StringBuilder path, int limit, List<string> result)
    {
        if (node.IsWord)
        {
            result.Add(path.ToString());
            if (result.Count == limit)
                return false;
        }

        foreach (var (ch, child) in node.Children)
        {
            path.Append(ch);
            var goOn = Collect(child, path, limit, result);
            path.Length--;
            if (!goOn)
                return false;
        }

        return true;
    }

    // Возвращает true, если слово было и удалено.
    // На обратном пути удаляет ребёнка, если тот стал "мёртвым".
    private static bool RemoveRecursive(Node node, string word, int index)
    {
        if (index == word.Length)
        {
            if (!node.IsWord)
                return false;
            node.IsWord = false;
            return true;
        }

        var ch = word[index];
        if (!node.Children.TryGetValue(ch, out var child))
            return false;

        if (!RemoveRecursive(child, word, index + 1))
            return false;

        if (!child.IsWord && child.Children.Count == 0)
            node.Children.Remove(ch);

        return true;
    }

    private static void ValidateWord(string word)
    {
        ArgumentException.ThrowIfNullOrEmpty(word);
    }
}
