namespace Tasks.Task149_OrderBook;

// ============================================================================
// Задача 149: книга заявок на SortedDictionary
// ============================================================================
//
// Контекст. Биржевой стакан: заявки на покупку (bids) и продажу (asks)
// сгруппированы по цене. Лучшая цена покупки — самая высокая, лучшая цена
// продажи — самая низкая. Внутри одной цены заявки исполняются в порядке
// поступления (FIFO).
//
// Требования:
//   1. AddBid(price, qty) / AddAsk(price, qty) — выставляют лимитную заявку.
//      price <= 0 или qty <= 0 -> ArgumentOutOfRangeException.
//   2. BestBid — наивысшая цена покупки, BestAsk — наименьшая цена продажи;
//      сторона пуста -> null.
//   3. MarketBuy(qty) — покупка по рынку: берёт заявки на продажу от самой
//      дешёвой цены и дальше, внутри цены — по очереди. Возвращает список
//      сделок (Price, Qty); если ликвидности не хватило, исполняется
//      столько, сколько есть (остальное пропадает). qty <= 0 ->
//      ArgumentOutOfRangeException.
//   4. MarketSell(qty) — симметрично по заявкам на покупку, от самой высокой
//      цены вниз.
//   5. Depth(isBid, levels) — первые levels уровней стороны: (Price, TotalQty),
//      лучшая цена первой.
//   6. Опустевший уровень цены удаляется из словаря целиком.
//
// Подумай, прежде чем писать:
//   • Как сделать SortedDictionary, у которого «первый» ключ — наибольший?
//     (Компаратор в обратную сторону.)
//   • У SortedDictionary нет прямого доступа к первому ключу. Как получить
//     его за O(log n)? (foreach и сразу return: перечислитель идёт по левой ветке.)
//   • Что делать с заявкой, исполненной частично? (Уменьшить остаток, оставить
//     в голове очереди.)
//
// Проверка:  dotnet test --filter "FullyQualifiedName~Task149_"
// ============================================================================

public readonly record struct Fill(decimal Price, int Qty);

public sealed class OrderBook
{
    public decimal? BestBid => throw new NotImplementedException();

    public decimal? BestAsk => throw new NotImplementedException();

    public void AddBid(decimal price, int qty) => throw new NotImplementedException();

    public void AddAsk(decimal price, int qty) => throw new NotImplementedException();

    public IReadOnlyList<Fill> MarketBuy(int qty) => throw new NotImplementedException();

    public IReadOnlyList<Fill> MarketSell(int qty) => throw new NotImplementedException();

    public IReadOnlyList<(decimal Price, int TotalQty)> Depth(bool isBid, int levels) =>
        throw new NotImplementedException();
}
