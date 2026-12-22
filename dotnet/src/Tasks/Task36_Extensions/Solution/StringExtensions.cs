using System.Text;

namespace Tasks.Task36_Extensions.Solution;

// ============================================================================
// РЕШЕНИЕ задачи 36. Не подглядывай, пока не попробуешь сам :)
// ============================================================================
//
// "x.Truncate(5)" — это синтаксический сахар для StringExtensions.Truncate(x, 5).
// Extension-метод видит только публичные члены типа. Если у самого типа есть
// метод с такой же сигнатурой, всегда побеждает метод типа.
//
// Так как вызов статический, x может быть null: проверка делается внутри
// метода (как в LINQ).
//
// Batches разделён на проверку аргументов и итератор. Код с yield начинает
// выполняться только при первом MoveNext, поэтому проверка внутри него
// сработала бы не при вызове, а при переборе.
//
// В .NET уже есть Enumerable.Chunk (массивы); здесь свой вариант с List.
// ============================================================================

public static class StringExtensions
{
    public static string Truncate(this string text, int maxLength, string suffix = "...")
    {
        ArgumentNullException.ThrowIfNull(text);
        ArgumentNullException.ThrowIfNull(suffix);
        ArgumentOutOfRangeException.ThrowIfLessThan(maxLength, suffix.Length);

        return text.Length <= maxLength
            ? text
            : string.Concat(text.AsSpan(0, maxLength - suffix.Length), suffix);
    }

    public static string ToSlug(this string text)
    {
        ArgumentNullException.ThrowIfNull(text);

        var builder = new StringBuilder();
        var pendingDash = false;
        foreach (var c in text)
        {
            if (char.IsLetterOrDigit(c))
            {
                if (pendingDash && builder.Length > 0) builder.Append('-');
                pendingDash = false;
                builder.Append(char.ToLowerInvariant(c));
            }
            else
            {
                pendingDash = true;
            }
        }

        return builder.ToString();
    }

    public static bool ContainsIgnoreCase(this string text, string part)
    {
        ArgumentNullException.ThrowIfNull(text);
        ArgumentNullException.ThrowIfNull(part);

        return text.Contains(part, StringComparison.OrdinalIgnoreCase);
    }
}

public static class EnumerableExtensions
{
    public static IEnumerable<IReadOnlyList<T>> Batches<T>(this IEnumerable<T> source, int size)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentOutOfRangeException.ThrowIfLessThan(size, 1);

        return Iterate(source, size);

        static IEnumerable<IReadOnlyList<T>> Iterate(IEnumerable<T> source, int size)
        {
            var batch = new List<T>(size);
            foreach (var item in source)
            {
                batch.Add(item);
                if (batch.Count == size)
                {
                    yield return batch;
                    batch = new List<T>(size);
                }
            }

            if (batch.Count > 0) yield return batch;
        }
    }
}
