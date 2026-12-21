using System.Globalization;

namespace Tasks.Task29_SpanParser.Solution;

// ============================================================================
// РЕШЕНИЕ задачи 29. Не подглядывай, пока не попробуешь сам :)
// ============================================================================
//
// Срез span[a..b] — это просто (ссылка, длина): данные не копируются и память
// не выделяется. Substring создаёт новую строку, и её потом убирает GC.
//
// ReadOnlySpan — ref struct: живёт только на стеке. Поэтому его нельзя
// положить в поле класса или в лямбду, а в async-методе — держать через await
// (после await стек уже другой). Для таких случаев есть Memory<T>: обычная
// структура, из неё в нужный момент берут .Span. Она может лежать в поле, но
// захватывать её приходится явно, а доступ к Span чуть дороже.
//
// Отсюда и форма API: out ReadOnlySpan<char> допустим, потому что метод
// синхронный, а результат — срез входа, живущий не дольше самого входа.
//
// Цикл съедает входной span: input = input[(end + 1)..]. Это тоже срез,
// без копирования.
//
// Строка неявно приводится к ReadOnlySpan<char> (AsSpan), без копирования.
// ToString() у span — наоборот, создаёт новую строку, поэтому в горячем
// пути его не вызываем.
//
// int.TryParse принимает ReadOnlySpan<char>, так что значение разбирается
// прямо из среза.
// ============================================================================

public static class KeyValueParser
{
    public static bool TryGetValue(ReadOnlySpan<char> input, ReadOnlySpan<char> key, out ReadOnlySpan<char> value)
    {
        key = key.Trim();
        if (!key.IsEmpty)
        {
            while (TryReadPair(ref input, out var currentKey, out var currentValue))
            {
                if (currentKey.Equals(key, StringComparison.OrdinalIgnoreCase))
                {
                    value = currentValue;
                    return true;
                }
            }
        }

        value = default;
        return false;
    }

    public static long SumInts(ReadOnlySpan<char> input)
    {
        long sum = 0;
        while (TryReadPair(ref input, out _, out var value))
        {
            if (int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var number))
                sum += number;
        }

        return sum;
    }

    private static bool TryReadPair(scoped ref ReadOnlySpan<char> rest, out ReadOnlySpan<char> key, out ReadOnlySpan<char> value)
    {
        while (!rest.IsEmpty)
        {
            ReadOnlySpan<char> segment;
            var end = rest.IndexOf(';');
            if (end < 0)
            {
                segment = rest;
                rest = default;
            }
            else
            {
                segment = rest[..end];
                rest = rest[(end + 1)..];
            }

            var equals = segment.IndexOf('=');
            if (equals < 0) continue;

            key = segment[..equals].Trim();
            if (key.IsEmpty) continue;

            value = segment[(equals + 1)..].Trim();
            return true;
        }

        key = default;
        value = default;
        return false;
    }
}
