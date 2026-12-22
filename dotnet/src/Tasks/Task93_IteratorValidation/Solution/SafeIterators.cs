namespace Tasks.Task93_IteratorValidation.Solution;

// ============================================================================
// РЕШЕНИЕ задачи 93. Не подглядывай, пока не попробуешь сам :)
// ============================================================================
//
// Метод с yield return компилируется в класс-конечный автомат. Сам вызов
// метода только создаёт этот объект и возвращает его, тело (включая
// проверки в начале) не выполняется до первого MoveNext(), то есть до
// первого foreach/ToList/First.
//
// Если написать так:
//
//     static IEnumerable<T> Take<T>(IEnumerable<T> s, int n)
//     {
//         ArgumentNullException.ThrowIfNull(s);   // выполнится ПОЗЖЕ!
//         ...
//         yield return ...
//     }
//
// то Take(null, 5) спокойно вернёт объект, и исключение вылетит в совсем
// другом месте, например в UI-потоке при привязке данных. Поэтому делим:
// обычный метод проверяет аргументы и вызывает итератор (локальную
// функцию или приватный метод). Так устроены Enumerable.Take, Where и др.
// в BCL.
//
// Почему после count-го элемента НЕ нужно читать из источника дальше:
//   • `foreach` вызывает MoveNext() для каждого следующего элемента; если
//     написать `if (taken == count) yield break;` ПОСЛЕ чтения очередного
//     элемента, мы прочитаем лишний (побочные эффекты, лишнее время,
//     зависание на бесконечных/сетевых потоках). Поэтому выходим сразу
//     после выдачи последнего нужного элемента, а при count == 0 — вообще
//     не создаём перечислитель.
//
// Каждый новый foreach по результату запускает итератор заново, и
// источник перебирается снова (для одноразовых источников это ошибка,
// отсюда предупреждение «possible multiple enumeration»).
//
// Chunk: буфер нужен новый для каждой части, иначе потребитель получит один
// и тот же массив, который мы затираем на следующей итерации.
// ============================================================================

public static class SafeIterators
{
    public static IEnumerable<T> Take<T>(IEnumerable<T> source, int count)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentOutOfRangeException.ThrowIfNegative(count);

        return Iterate();

        IEnumerable<T> Iterate()
        {
            if (count == 0) yield break;

            var taken = 0;
            foreach (var item in source)
            {
                yield return item;
                if (++taken == count) yield break;
            }
        }
    }

    public static IEnumerable<T[]> Chunk<T>(IEnumerable<T> source, int size)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(size);

        return Iterate();

        IEnumerable<T[]> Iterate()
        {
            var buffer = new List<T>(size);
            foreach (var item in source)
            {
                buffer.Add(item);
                if (buffer.Count == size)
                {
                    yield return buffer.ToArray();
                    buffer.Clear();
                }
            }

            if (buffer.Count > 0)
                yield return buffer.ToArray();
        }
    }

    public static IEnumerable<int> Countdown(int from)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(from);

        return Iterate();

        IEnumerable<int> Iterate()
        {
            for (var i = from; i >= 0; i--)
                yield return i;
        }
    }
}
