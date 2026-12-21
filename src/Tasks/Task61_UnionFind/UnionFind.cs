namespace Tasks.Task61_UnionFind;

// ============================================================================
// Задача 61: система непересекающихся множеств (Union-Find / DSU)
// ============================================================================
//
// Контекст. Есть N элементов, сначала каждый сам по себе. Нужно быстро
// объединять группы и спрашивать "в одной ли группе a и b".
// Применения: компоненты связности, алгоритм Краскала, объединение аккаунтов.
//
// Требования (элементы пронумерованы 0..count-1):
//   1. Find(x) — представитель (корень) группы элемента x. Для элементов одной
//      группы — один и тот же. Реализация без рекурсии: на цепочке из миллиона
//      элементов не должно быть StackOverflow.
//   2. Union(a, b) — объединить группы; true, если группы были разными, и false,
//      если a и b уже в одной группе.
//   3. Connected(a, b) — в одной ли группе.
//   4. ComponentCount — число групп (в начале равно count).
//   5. SizeOf(x) — размер группы элемента x.
//   6. count < 0 -> ArgumentOutOfRangeException; индекс вне 0..count-1 ->
//      ArgumentOutOfRangeException.
//   7. Миллион операций выполняется за доли секунды (нужны оптимизации
//      "сжатие пути" и "объединение по размеру/рангу").
//
// Подумай, прежде чем писать:
//   • Как хранить леса деревьев в одном массиве parent?
//   • Почему без оптимизаций дерево превращается в цепочку и Find — O(n)?
//   • Что такое сжатие пути (path compression/halving) и union by size?
//   • Что значит "почти O(1)" — обратная функция Аккермана?
//
// Проверка:  dotnet test --filter "FullyQualifiedName~Task61_"
// ============================================================================

public sealed class UnionFind
{
    public UnionFind(int count) => throw new NotImplementedException();

    public int ComponentCount => throw new NotImplementedException();

    public int Find(int x) => throw new NotImplementedException();

    public bool Union(int a, int b) => throw new NotImplementedException();

    public bool Connected(int a, int b) => throw new NotImplementedException();

    public int SizeOf(int x) => throw new NotImplementedException();
}
