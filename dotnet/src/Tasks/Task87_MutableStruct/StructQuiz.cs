namespace Tasks.Task87_MutableStruct;

// ============================================================================
// Задача 87: Изменяемые структуры (ловушка «изменил копию»)
// ============================================================================
//
// Ознакомительная задача-викторина. Counter — struct с мутирующим методом.
// Предскажи БЕЗ запуска кода, чему будет равен Value в каждом из 8
// сценариев StructQuiz.Actual(), и впиши ответы в Expected() в том же порядке.
//
// Подумай, прежде чем писать:
//   • Когда struct копируется: присваивание, передача в метод, чтение из
//     List<T>[i] и Dictionary[key], переменная foreach, readonly-поле, unbox?
//   • Почему `list[0].Value = 5` не компилируется, а `list[0].Increment()`
//     компилируется, но ничего не меняет?
//   • Почему элемент МАССИВА меняется «на месте»? Что такое ref-локальная
//     переменная и CollectionsMarshal.AsSpan?
//   • Почему изменяемые struct считаются плохой идеей?
//
// Проверка:  dotnet test --filter "FullyQualifiedName~Task87_"
// ============================================================================

public struct Counter
{
    public int Value;

    public void Increment() => Value++;
}

public sealed class Holder
{
    private readonly Counter _counter = new();

    public int Value => _counter.Value;

    public void Bump() => _counter.Increment();
}

public static class StructQuiz
{
    // Реальные значения. Их менять не нужно.
    public static int[] Actual()
    {
        // 1. элемент списка
        var list = new List<Counter> { new() };
        list[0].Increment();
        var r1 = list[0].Value;

        // 2. элемент массива
        var array = new Counter[1];
        array[0].Increment();
        var r2 = array[0].Value;

        // 3. readonly-поле класса
        var holder = new Holder();
        holder.Bump();
        var r3 = holder.Value;

        // 4. переменная цикла foreach
        var items = new Counter[1];
        foreach (var item in items)
            item.Increment();
        var r4 = items[0].Value;

        // 5. присваивание
        var a = new Counter();
        var b = a;
        b.Increment();
        var r5 = a.Value;

        // 6. ref-локальная переменная на элемент списка
        ref var element = ref System.Runtime.InteropServices.CollectionsMarshal.AsSpan(list)[0];
        element.Increment();
        var r6 = list[0].Value;

        // 7. значение в словаре
        var dictionary = new Dictionary<string, Counter> { ["k"] = new() };
        dictionary["k"].Increment();
        var r7 = dictionary["k"].Value;

        // 8. упакованный struct
        object boxed = new Counter();
        ((Counter)boxed).Increment();
        var r8 = ((Counter)boxed).Value;

        return [r1, r2, r3, r4, r5, r6, r7, r8];
    }

    // Твои предсказания: 8 чисел в порядке сценариев 1-8.
    public static int[] Expected() => throw new NotImplementedException();
}
