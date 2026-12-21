namespace Tasks.Task91_Variance;

// ============================================================================
// Задача 91: Ковариантность и контравариантность
// ============================================================================
//
// Ознакомительная задача: когда можно подставить «более производный» или
// «более базовый» тип вместо ожидаемого в обобщениях. Классическая тема
// собеседований.
//
// Иерархия: Fruit <- Apple, Fruit <- Banana.
//
// 1. Интерфейсы IProducer<T> (только ВЫДАЁТ T) и IConsumer<T> (только
//    ПРИНИМАЕТ T) объявлены ниже БЕЗ вариантности. Поставь модификаторы
//    `out` и `in` там, где это допустимо, чтобы:
//      • IProducer<Apple> подходил туда, где ждут IProducer<Fruit>;
//      • IConsumer<Fruit> подходил туда, где ждут IConsumer<Apple>.
// 2. VarianceWarmup.AsFruits(apples) — отдать List<Apple> как
//    IReadOnlyList<Fruit> БЕЗ копирования.
// 3. VarianceWarmup.TryStoreBanana(basket) — положить Banana в basket[0]
//    и вернуть true; если массив на самом деле Apple[] (ковариантность
//    массивов!) — вернуть false, а не упасть. Пустой массив ->
//    ArgumentException.
// 4. VarianceWarmup.Narrow(handler) — превратить Action<Fruit> в Action<Apple>.
//    VarianceWarmup.Widen(factory) — превратить Func<Apple> в Func<Fruit>.
//
// Подумай, прежде чем писать:
//   • Почему List<Apple> нельзя передать как List<Fruit>, а IEnumerable<Apple>
//     как IEnumerable<Fruit> можно?
//   • Почему `out` допускает T только в позициях «выход», а `in` — только
//     «вход»? Что сломалось бы, будь иначе?
//   • Почему массивы ковариантны и чем это опасно?
//   • Работает ли вариантность для значимых типов (IEnumerable<int> -> object)?
//
// Проверка:  dotnet test --filter "FullyQualifiedName~Task91_"
// ============================================================================

public class Fruit
{
    public virtual string Name => "fruit";
}

public class Apple : Fruit
{
    public override string Name => "apple";
}

public class Banana : Fruit
{
    public override string Name => "banana";
}

public interface IProducer<T>
{
    T Make();
}

public interface IConsumer<T>
{
    void Accept(T item);
}

public sealed class ApplePicker : IProducer<Apple>
{
    public Apple Make() => new();
}

public sealed class FruitBasket : IConsumer<Fruit>
{
    public List<Fruit> Items { get; } = [];

    public void Accept(Fruit item) => Items.Add(item);
}

public static class VarianceWarmup
{
    public static IReadOnlyList<Fruit> AsFruits(List<Apple> apples) => throw new NotImplementedException();

    public static bool TryStoreBanana(Fruit[] basket) => throw new NotImplementedException();

    public static Action<Apple> Narrow(Action<Fruit> handler) => throw new NotImplementedException();

    public static Func<Fruit> Widen(Func<Apple> factory) => throw new NotImplementedException();
}
