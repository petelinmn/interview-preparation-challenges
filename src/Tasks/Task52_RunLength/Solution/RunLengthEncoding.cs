using System.Text;

namespace Tasks.Task52_RunLength.Solution;

// ============================================================================
// РЕШЕНИЕ задачи 52. Не подглядывай, пока не попробуешь сам :)
// ============================================================================
//
// Одиночные символы без числа ("ab") сделали бы запись неоднозначной: "ab" —
// это "ab" или "a" + "b"? Поэтому число пишем всегда, а цифры во входе
// запрещаем (иначе "11" — это "один символ '1'" или "одиннадцать чего-то"?).
//
// Encode — один проход: растём "серию", пока символ тот же, и при смене пишем
// "число + символ". StringBuilder — чтобы не копировать строку на каждый шаг.
//
// Decode читает число (накапливаем цифры через checked, чтобы поймать
// переполнение), затем символ. Разбор — простой конечный автомат из двух
// состояний: "читаем число" и "читаем символ".
//
// Длина результата Decode может быть огромной ("2147483647a"): в реальном
// коде проверяют лимит до выделения памяти.
// ============================================================================

public static class RunLengthEncoding
{
    public static string Encode(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        if (text.Any(char.IsDigit))
            throw new ArgumentException("Text must not contain digits.", nameof(text));

        var builder = new StringBuilder();
        var index = 0;
        while (index < text.Length)
        {
            var symbol = text[index];
            var start = index;
            while (index < text.Length && text[index] == symbol) index++;

            builder.Append(index - start).Append(symbol);
        }

        return builder.ToString();
    }

    public static string Decode(string encoded)
    {
        ArgumentNullException.ThrowIfNull(encoded);

        var builder = new StringBuilder();
        var index = 0;
        while (index < encoded.Length)
        {
            var count = 0;
            var digits = 0;
            while (index < encoded.Length && char.IsAsciiDigit(encoded[index]))
            {
                try
                {
                    count = checked(count * 10 + (encoded[index] - '0'));
                }
                catch (OverflowException e)
                {
                    throw new FormatException("Count does not fit into int.", e);
                }

                index++;
                digits++;
            }

            if (digits == 0) throw new FormatException($"Count expected at position {index}.");
            if (count == 0) throw new FormatException($"Count must be positive (position {index}).");
            if (index == encoded.Length) throw new FormatException("Symbol expected after the count.");

            builder.Append(encoded[index], count);
            index++;
        }

        return builder.ToString();
    }
}
