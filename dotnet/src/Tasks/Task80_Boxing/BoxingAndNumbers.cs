namespace Tasks.Task80_Boxing;

// ============================================================================
// Задача 80: Упаковка (boxing) и обобщённая арифметика
// ============================================================================
//
// Ознакомительная задача: что происходит, когда значимый тип попадает в
// object, и как этого избежать.
//
// 1. NumericSum.SumBoxed(values) -> double
//    Складывает числа, лежащие в object: sbyte, byte, short, ushort, int,
//    uint, long, ulong, float, double, decimal. Любой другой тип (string,
//    bool, char, null...) -> ArgumentException с именем типа в тексте.
//    Нельзя использовать Convert.ToDouble: он тихо превращает "5" в 5.
//    Нельзя `(double)obj`: для упакованного int это InvalidCastException.
//
// 2. NumericSum.Sum<T>(values) -> T, где T : INumber<T>
//    Сумма без упаковки и без дублирования кода под int, long, double...
//    Пустая последовательность -> T.Zero.
//
// 3. BoxingQuiz: ответь на 7 вопросов, НЕ запуская код. Метод Actual()
//    выполняет проверки по-настоящему, а Expected() должен вернуть твои
//    предсказания в том же порядке (true/false). Тест сравнивает их.
//
// Подумай, прежде чем писать:
//   • Где в коде выше возникает упаковка? Что она стоит (аллокация в куче)?
//   • Почему распаковать можно ТОЛЬКО в точно тот же тип?
//   • Чем помогает ограничение where T : struct против object / generic?
//
// Проверка:  dotnet test --filter "FullyQualifiedName~Task80_"
// ============================================================================

public static class NumericSum
{
    public static double SumBoxed(IEnumerable<object?> values) => throw new NotImplementedException();

    public static T Sum<T>(IEnumerable<T> values) where T : System.Numerics.INumber<T> =>
        throw new NotImplementedException();
}

public static class BoxingQuiz
{
    // Реальные результаты. Их менять не нужно.
    public static bool[] Actual()
    {
        object five = 5;
        object otherFive = 5;
        object fiveLong = 5L;

        bool unboxToLongFails;
        try
        {
            _ = (long)five;
            unboxToLongFails = false;
        }
        catch (InvalidCastException)
        {
            unboxToLongFails = true;
        }

        return
        [
            ReferenceEquals(five, otherFive),   // 1
            five.Equals(otherFive),             // 2
            five.Equals(fiveLong),              // 3
            five == otherFive,                  // 4  (оба операнда имеют тип object)
            5 == 5L,                            // 5
            five is int,                        // 6
            unboxToLongFails,                   // 7
        ];
    }

    // Твои предсказания: 7 значений в порядке пунктов 1-7.
    public static bool[] Expected() => throw new NotImplementedException();
}
