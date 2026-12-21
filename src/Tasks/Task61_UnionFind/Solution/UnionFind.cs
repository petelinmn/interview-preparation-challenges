namespace Tasks.Task61_UnionFind.Solution;

// ============================================================================
// РЕШЕНИЕ задачи 61. Не подглядывай, пока не попробуешь сам :)
// ============================================================================
//
// _parent[i] — родитель элемента i; у корня _parent[i] == i. Группа — это
// дерево, её представитель — корень.
//
// Без оптимизаций Union(0,1), Union(1,2), ... строит цепочку, и Find становится
// O(n). Два приёма:
//
//  1. Объединение по размеру: меньшее дерево подвешиваем к большему. Высота
//     дерева не больше log2(n).
//  2. Сжатие пути (здесь — "половинное", path halving): пока идём к корню,
//     перекидываем каждый узел на дедушку. Деревья становятся почти плоскими.
//
// Вместе они дают амортизированно O(alpha(n)) на операцию, где alpha — обратная
// функция Аккермана (практически константа, не больше 4-5).
//
// Find написан циклом, а не рекурсией: рекурсивная версия на цепочке в миллион
// узлов упала бы с StackOverflow.
// ============================================================================

public sealed class UnionFind
{
    private readonly int[] _parent;
    private readonly int[] _size;

    public UnionFind(int count)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(count);

        _parent = new int[count];
        _size = new int[count];
        for (var i = 0; i < count; i++)
        {
            _parent[i] = i;
            _size[i] = 1;
        }

        ComponentCount = count;
    }

    public int ComponentCount { get; private set; }

    public int Find(int x)
    {
        Check(x);

        while (_parent[x] != x)
        {
            _parent[x] = _parent[_parent[x]]; // path halving
            x = _parent[x];
        }

        return x;
    }

    public bool Union(int a, int b)
    {
        var rootA = Find(a);
        var rootB = Find(b);
        if (rootA == rootB) return false;

        if (_size[rootA] < _size[rootB]) (rootA, rootB) = (rootB, rootA);

        _parent[rootB] = rootA;
        _size[rootA] += _size[rootB];
        ComponentCount--;
        return true;
    }

    public bool Connected(int a, int b) => Find(a) == Find(b);

    public int SizeOf(int x) => _size[Find(x)];

    private void Check(int x)
    {
        if ((uint)x >= (uint)_parent.Length) throw new ArgumentOutOfRangeException(nameof(x));
    }
}
