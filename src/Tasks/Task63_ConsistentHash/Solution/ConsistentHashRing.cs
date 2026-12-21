namespace Tasks.Task63_ConsistentHash.Solution;

// ============================================================================
// РЕШЕНИЕ задачи 63. Не подглядывай, пока не попробуешь сам :)
// ============================================================================
//
// "hash % N": при смене N значение меняется почти у всех ключей, то есть почти
// весь кэш "промахивается". На кольце сервер владеет только дугами перед
// своими точками, поэтому добавление сервера отнимает у каждого соседа лишь
// часть дуги, а удаление отдаёт его дуги следующим по кольцу точкам.
//
// Одна точка на сервер даёт неравномерные дуги: один сервер может получить
// 60% ключей, другой 5%. Много виртуальных узлов (обычно 100-200) усредняют
// размеры: относительное отклонение ~1/sqrt(virtualNodes).
//
// Кольцо хранится в SortedList<uint, string> (точка -> сервер): отсортировано,
// а Keys[i] и Values[i] доступны по позиции за O(1), поэтому "первая точка
// >= h" ищется обычным бинарным поиском за O(log n) (lower bound).
// Добавление и удаление — O(virtualNodes * n) из-за сдвига элементов массива;
// для небольших колец этого достаточно. Для частых изменений берут
// SortedDictionary/SortedSet.
//
// Хеш передаётся параметром: string.GetHashCode в .NET рандомизируется при
// каждом запуске процесса, и два сервиса увидели бы разные кольца.
// В продакшене берут стабильный хеш (xxHash, MurmurHash, SHA-256).
//
// Если точка сервера совпала с чужой (коллизия), TryAdd оставляет первую; при
// удалении снимаем только свои точки (проверка владельца).
// ============================================================================

public sealed class ConsistentHashRing
{
    private readonly int _virtualNodes;
    private readonly Func<string, uint> _hash;
    private readonly HashSet<string> _nodes = new(StringComparer.Ordinal);
    private readonly SortedList<uint, string> _ring = new();

    public ConsistentHashRing(int virtualNodes, Func<string, uint> hash)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(virtualNodes, 1);
        ArgumentNullException.ThrowIfNull(hash);

        _virtualNodes = virtualNodes;
        _hash = hash;
    }

    public IReadOnlyCollection<string> Nodes => _nodes;

    public void AddNode(string node)
    {
        ArgumentNullException.ThrowIfNull(node);
        if (!_nodes.Add(node)) throw new ArgumentException($"Node '{node}' already exists.", nameof(node));

        for (var i = 0; i < _virtualNodes; i++)
            _ring.TryAdd(_hash($"{node}#{i}"), node);
    }

    public bool RemoveNode(string node)
    {
        ArgumentNullException.ThrowIfNull(node);
        if (!_nodes.Remove(node)) return false;

        for (var i = 0; i < _virtualNodes; i++)
        {
            var point = _hash($"{node}#{i}");
            if (_ring.TryGetValue(point, out var owner) && owner == node)
                _ring.Remove(point);
        }

        return true;
    }

    public string GetNode(string key)
    {
        ArgumentNullException.ThrowIfNull(key);
        if (_ring.Count == 0) throw new InvalidOperationException("The ring is empty.");

        var hash = _hash(key);
        var points = _ring.Keys;

        // lower bound: первая позиция, где точка >= hash
        int low = 0, high = points.Count;
        while (low < high)
        {
            var middle = low + (high - low) / 2;
            if (points[middle] < hash) low = middle + 1;
            else high = middle;
        }

        if (low == points.Count) low = 0; // заворачиваем через начало кольца
        return _ring.Values[low];
    }
}
