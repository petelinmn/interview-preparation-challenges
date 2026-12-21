namespace Tasks.Task41_Delegates;

// ============================================================================
// Задача 41: делегаты, события, замыкания
// ============================================================================
//
// Ознакомительная задача: event, EventHandler<T>, Func/Action, лямбды,
// замыкание (closure).
//
// Требования:
//   1. ObservableCounter: Value (начально 0), Add(delta), Increment(), Reset().
//      Событие Changed (EventHandler<int>) вызывается ПОСЛЕ изменения, sender —
//      сам счётчик, аргумент — новое значение. Если значение не изменилось
//      (Add(0), Reset при Value == 0), событие не вызывается.
//   2. Подписчиков может быть несколько и не быть вовсе; отписка через "-="
//      работает.
//   3. Functional.Compose(steps) — функция, которая применяет шаги слева
//      направо: Compose(x => x + 1, x => x * 2)(3) == 8. Без шагов — тождество.
//   4. Functional.MakeCounter(start) — функция, которая при каждом вызове
//      возвращает start, start + 1, ... Счётчики независимы друг от друга.
//
// Подумай, прежде чем писать:
//   • Чем event отличается от публичного поля-делегата?
//   • Почему вызывают "Changed?.Invoke(...)", а не "Changed(...)"?
//   • Что такое замыкание и где живёт захваченная переменная?
//   • Чем Func<T> отличается от Action<T> и Predicate<T>?
//
// Проверка:  dotnet test --filter "FullyQualifiedName~Task41_"
// ============================================================================

public sealed class ObservableCounter
{
    public event EventHandler<int>? Changed;

    private int _value = 0;
    public int Value => _value;

    public void Add(int delta)
    {
        _value += delta;
        Changed?.Invoke(this, _value);
    }

    public void Increment()
    {
        _value++;
        Changed?.Invoke(this, _value);
    }

    public void Reset()
    {
        _value = 0;
        Changed?.Invoke(this, _value);
    }
}
public static class Functional
{
    public static Func<T, T> Compose<T>(params Func<T, T>[] steps)
    {
        return (T t) =>
        {
            foreach (var step in steps)
            {
                t = step(t);
            }

            return t;
        };
    }

    public static Func<int> MakeCounter(int start = 0)
    {
        return () => start++;
    }
}
