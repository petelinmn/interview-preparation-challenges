namespace Tasks.Task91_Variance.Solution;

// ============================================================================
// РЕШЕНИЕ задачи 91. Не подглядывай, пока не попробуешь сам :)
// ============================================================================
//
// Вариантность обобщённых интерфейсов и делегатов:
//
//   • КОВАРИАНТНОСТЬ (`out T`): IProducer<Apple> -> IProducer<Fruit>.
//     Производитель яблок — тоже производитель фруктов. T можно только
//     ВОЗВРАЩАТЬ (позиция «выход»). Примеры: IEnumerable<out T>,
//     IReadOnlyList<out T>, Func<out TResult>.
//
//   • КОНТРАВАРИАНТНОСТЬ (`in T`): IConsumer<Fruit> -> IConsumer<Apple>.
//     Тот, кто умеет принимать ЛЮБЫЕ фрукты, справится и с яблоками. T можно
//     только ПРИНИМАТЬ (позиция «вход»). Примеры: IComparer<in T>,
//     Action<in T>, IEqualityComparer<in T>.
//
//   • Если T и принимается, и возвращается (List<T>, IList<T>), вариантность
//     невозможна: иначе можно было бы через List<Fruit> (на самом деле
//     List<Apple>) положить банан в список яблок. Поэтому List<Apple> нельзя
//     присвоить List<Fruit>, а IReadOnlyList<Apple> можно к IReadOnlyList<Fruit>.
//
// Ограничения: вариантность только для интерфейсов и делегатов (не классов)
// и только для ССЫЛОЧНЫХ типов-аргументов: IEnumerable<int> нельзя
// привести к IEnumerable<object>, так как нужна упаковка (значит, другое
// представление в памяти).
//
// Массивы ковариантны с момента появления .NET (Apple[] -> Fruit[]), но
// небезопасны: проверка типа записи происходит ВО ВРЕМЯ ВЫПОЛНЕНИЯ, и
// запись Banana в массив, который на самом деле Apple[], даёт
// ArrayTypeMismatchException. Поэтому в новом коде лучше IReadOnlyList<T>.
//
// Narrow/Widen — вариантность делегатов: Action<Fruit> подставляется вместо
// Action<Apple> (контравариантность), Func<Apple> вместо Func<Fruit>
// (ковариантность). Компилятор делает это неявно, без обёртки.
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

public interface IProducer<out T>
{
    T Make();
}

public interface IConsumer<in T>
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
    public static IReadOnlyList<Fruit> AsFruits(List<Apple> apples)
    {
        ArgumentNullException.ThrowIfNull(apples);
        return apples;
    }

    public static bool TryStoreBanana(Fruit[] basket)
    {
        ArgumentNullException.ThrowIfNull(basket);
        if (basket.Length == 0) throw new ArgumentException("Массив пуст.", nameof(basket));

        try
        {
            basket[0] = new Banana();
            return true;
        }
        catch (ArrayTypeMismatchException)
        {
            return false;
        }
    }

    public static Action<Apple> Narrow(Action<Fruit> handler)
    {
        ArgumentNullException.ThrowIfNull(handler);
        return handler;
    }

    public static Func<Fruit> Widen(Func<Apple> factory)
    {
        ArgumentNullException.ThrowIfNull(factory);
        return factory;
    }
}
