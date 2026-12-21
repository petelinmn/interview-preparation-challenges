namespace Tasks.Task62_SlidingWindow.Solution;

// ============================================================================
// РЕШЕНИЕ задачи 62. Не подглядывай, пока не попробуешь сам :)
// ============================================================================
//
// Монотонная очередь. Храним индексы кандидатов на максимум, так что значения
// по очереди идут по убыванию: слева (голова) — текущий максимум окна.
//
// Приходит элемент numbers[i]:
//   1. С конца выбрасываем все индексы, чьи значения <= numbers[i]: пока в
//      окне есть более правый и не меньший элемент, левые никогда не станут
//      максимумом.
//   2. Добавляем i в конец.
//   3. Если голова вышла за левую границу окна (индекс <= i - k), убираем её.
//   4. Начиная с i = k - 1, голова — ответ для текущего окна.
//
// Индексы нужны, чтобы понимать, что элемент покинул окно. Каждый индекс
// добавляется и удаляется не более раза: O(n) всего.
//
// Двустороннюю очередь реализуем массивом индексов и двумя указателями
// [head, tail): так нет аллокаций на каждый элемент (LinkedList/Deque).
// Все индексы внутри очереди возрастают, поэтому массива размера n достаточно:
// tail никогда не превысит n.
//
// Наивное решение O(n * k) — вложенный цикл по окну.
// ============================================================================

public static class SlidingWindow
{
    public static int[] Max(int[] numbers, int k)
    {
        ArgumentNullException.ThrowIfNull(numbers);
        ArgumentOutOfRangeException.ThrowIfLessThan(k, 1);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(k, numbers.Length);

        var result = new int[numbers.Length - k + 1];
        var deque = new int[numbers.Length];
        int head = 0, tail = 0;

        for (var i = 0; i < numbers.Length; i++)
        {
            while (tail > head && numbers[deque[tail - 1]] <= numbers[i]) tail--;
            deque[tail++] = i;

            if (deque[head] <= i - k) head++;

            if (i >= k - 1) result[i - k + 1] = numbers[deque[head]];
        }

        return result;
    }
}
