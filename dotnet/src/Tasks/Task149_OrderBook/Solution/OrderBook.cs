namespace Tasks.Task149_OrderBook.Solution;

// ============================================================================
// РЕШЕНИЕ задачи 149. Не подглядывай, пока не попробуешь сам :)
// ============================================================================
//
// Каждая сторона — SortedDictionary<цена, Queue<остаток>>. Для asks обычный
// порядок (первый ключ — минимум), для bids компаратор перевёрнут, поэтому
// «лучшая цена» всегда первая. Первый элемент: First() у SortedDictionary
// создаёт перечислитель и берёт самый левый узел — O(log n).
//
// Исполнение: пока осталось что исполнять и сторона не пуста — берём лучший
// уровень, снимаем с головы очереди, частичное исполнение уменьшает остаток
// и оставляет заявку в голове. Пустой уровень удаляется.
// Нельзя менять словарь, пока по нему идёт перечислитель: берём лучший
// ключ в переменную и только потом правим.
// ============================================================================

public readonly record struct Fill(decimal Price, int Qty);

public sealed class OrderBook
{
    private readonly SortedDictionary<decimal, Queue<int>> _bids =
        new(Comparer<decimal>.Create((a, b) => b.CompareTo(a)));

    private readonly SortedDictionary<decimal, Queue<int>> _asks = new();

    public decimal? BestBid => Best(_bids);

    public decimal? BestAsk => Best(_asks);

    private static decimal? Best(SortedDictionary<decimal, Queue<int>> side)
    {
        foreach (var level in side)
            return level.Key;
        return null;
    }

    private static void Add(SortedDictionary<decimal, Queue<int>> side, decimal price, int qty)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(price);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(qty);
        if (!side.TryGetValue(price, out var queue))
            side[price] = queue = new Queue<int>();
        queue.Enqueue(qty);
    }

    public void AddBid(decimal price, int qty) => Add(_bids, price, qty);

    public void AddAsk(decimal price, int qty) => Add(_asks, price, qty);

    private static List<Fill> Take(SortedDictionary<decimal, Queue<int>> side, int qty)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(qty);
        var fills = new List<Fill>();
        while (qty > 0 && Best(side) is { } price)
        {
            var queue = side[price];
            var resting = queue.Peek();
            var take = Math.Min(resting, qty);
            fills.Add(new Fill(price, take));
            qty -= take;

            if (take == resting)
                queue.Dequeue();
            else
            {
                // Заявка исполнена частично: уменьшаем остаток в голове очереди.
                var rest = queue.ToArray();
                rest[0] -= take;
                queue.Clear();
                foreach (var r in rest)
                    queue.Enqueue(r);
            }

            if (queue.Count == 0)
                side.Remove(price);
        }

        return fills;
    }

    public IReadOnlyList<Fill> MarketBuy(int qty) => Take(_asks, qty);

    public IReadOnlyList<Fill> MarketSell(int qty) => Take(_bids, qty);

    public IReadOnlyList<(decimal Price, int TotalQty)> Depth(bool isBid, int levels) =>
        (isBid ? _bids : _asks).Take(Math.Max(levels, 0)).Select(l => (l.Key, l.Value.Sum())).ToList();
}
