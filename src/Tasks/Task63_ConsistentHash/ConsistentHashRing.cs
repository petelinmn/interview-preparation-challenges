namespace Tasks.Task63_ConsistentHash;

// ============================================================================
// Задача 63: консистентное хеширование (hash ring)
// ============================================================================
//
// Контекст. Ключи кэша распределены по N серверам. Если считать "hash % N", то
// при добавлении или удалении сервера почти все ключи переезжают на другие
// серверы. Консистентное хеширование перемещает лишь долю ключей ~1/N.
//
// Схема. Хеш-пространство (uint) замкнуто в кольцо. Каждый сервер ставит на
// кольцо virtualNodes точек: i-я точка сервера node имеет хеш hash($"{node}#{i}")
// для i = 0 .. virtualNodes-1. Ключ принадлежит серверу, чья точка — первая
// на кольце с хешем >= hash(key); если таких нет, ключ "заворачивается" на
// самую первую (наименьшую) точку кольца. Коллизии хешей точек не считаем.
//
// Требования:
//   1. AddNode(node) — добавить сервер; уже существующий -> ArgumentException.
//   2. RemoveNode(node) — убрать; false, если такого не было.
//   3. GetNode(key) — сервер для ключа; пустое кольцо -> InvalidOperationException.
//   4. Nodes — текущие серверы (порядок неважен).
//   5. Результат GetNode не зависит от порядка добавления серверов.
//   6. При добавлении сервера ключи либо остаются на прежнем сервере, либо
//      переходят на новый (никогда не между старыми); при удалении — переезжают
//      только ключи удалённого сервера.
//   7. virtualNodes < 1 -> ArgumentOutOfRangeException; null-аргументы ->
//      ArgumentNullException.
//
// Подумай, прежде чем писать:
//   • Зачем виртуальные узлы: что будет с балансом при одной точке на сервер?
//   • Как быстро найти "первую точку >= h"? (Бинарный поиск по отсортированным
//     точкам; SortedList даёт индексатор по позиции.)
//   • Чем хеш-функция string.GetHashCode не подходит (рандомизирована между
//     запусками) и почему хеш передаётся параметром?
//
// Проверка:  dotnet test --filter "FullyQualifiedName~Task63_"
// ============================================================================

public sealed class ConsistentHashRing
{
    public ConsistentHashRing(int virtualNodes, Func<string, uint> hash) => throw new NotImplementedException();

    public IReadOnlyCollection<string> Nodes => throw new NotImplementedException();

    public void AddNode(string node) => throw new NotImplementedException();

    public bool RemoveNode(string node) => throw new NotImplementedException();

    public string GetNode(string key) => throw new NotImplementedException();
}
