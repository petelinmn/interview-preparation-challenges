namespace Tasks.Task87_MutableStruct.Solution;

// ============================================================================
// РЕШЕНИЕ задачи 87. Не подглядывай, пока не попробуешь сам :)
// ============================================================================
//
// Struct — значимый тип: при присваивании, передаче в метод и чтении из
// «места, которое возвращает значение», копируется ВЕСЬ объект. Мутирующий
// метод, вызванный на копии, меняет копию и тут же теряется.
//
// Ответы: [0, 1, 0, 0, 0, 1, 0, 0]
//
//  1. list[0].Increment() == 0. Индексатор List<T> — это метод get_Item,
//     он возвращает КОПИЮ элемента. Поле присвоить (list[0].Value = 5)
//     компилятор запретит (CS1612), а вызов метода разрешит и молча
//     изменит копию. Это самая коварная форма ловушки.
//  2. array[0].Increment() == 1. Индексатор МАССИВА — не метод, а прямой
//     доступ к ячейке памяти (адрес элемента), поэтому метод вызывается
//     на самом элементе.
//  3. readonly-поле со struct: компилятор не может позволить изменить
//     содержимое readonly-поля, поэтому вызывает метод на «защитной копии»
//     (defensive copy). Результат 0. Объявите struct как `readonly struct`
//     (тогда копирование не нужно и метод не сможет мутировать): так делают
//     для Point, DateTime, Guid.
//  4. Переменная foreach — копия элемента и к тому же readonly. Increment()
//     меняет копию, в массиве остаётся 0.
//  5. `var b = a;` копирует struct; изменение b не затрагивает a.
//  6. `ref var element = ref CollectionsMarshal.AsSpan(list)[0]`: ref-локальная
//     переменная — это псевдоним ячейки внутри списка, без копии. Поэтому
//     изменение видно. (Опасно: если список перераспределит память
//     при добавлении, ссылка станет «устаревшей».)
//  7. dictionary["k"] — как в пункте 1: индексатор возвращает копию.
//     Чтобы изменить, нужно прочитать, изменить и записать обратно:
//     `var c = d["k"]; c.Increment(); d["k"] = c;` или
//     CollectionsMarshal.GetValueRefOrNullRef.
//  8. Приведение `(Counter)boxed` распаковывает КОПИЮ из кучи, изменение
//     этой копии не затрагивает упакованный объект.
//
// Вывод: структуры делайте неизменяемыми (readonly struct, свойства только
// для чтения, методы возвращают новое значение, как у DateTime.AddDays).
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
    public static int[] Actual()
    {
        var list = new List<Counter> { new() };
        list[0].Increment();
        var r1 = list[0].Value;

        var array = new Counter[1];
        array[0].Increment();
        var r2 = array[0].Value;

        var holder = new Holder();
        holder.Bump();
        var r3 = holder.Value;

        var items = new Counter[1];
        foreach (var item in items)
            item.Increment();
        var r4 = items[0].Value;

        var a = new Counter();
        var b = a;
        b.Increment();
        var r5 = a.Value;

        ref var element = ref System.Runtime.InteropServices.CollectionsMarshal.AsSpan(list)[0];
        element.Increment();
        var r6 = list[0].Value;

        var dictionary = new Dictionary<string, Counter> { ["k"] = new() };
        dictionary["k"].Increment();
        var r7 = dictionary["k"].Value;

        object boxed = new Counter();
        ((Counter)boxed).Increment();
        var r8 = ((Counter)boxed).Value;

        return [r1, r2, r3, r4, r5, r6, r7, r8];
    }

    public static int[] Expected() => [0, 1, 0, 0, 0, 1, 0, 0];
}
