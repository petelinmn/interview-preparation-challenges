namespace Tasks.Task30_Strings.Solution;

// ============================================================================
// РЕШЕНИЕ задачи 30. Не подглядывай, пока не попробуешь сам :)
// ============================================================================
//
// Строка неизменяема: "s += c" в цикле каждый раз создаёт новую строку и
// копирует старую, то есть O(n^2). Для сборки результата — StringBuilder.
//
// Split(null, RemoveEmptyEntries) делит по любым пробельным символам и
// выбрасывает пустые куски, поэтому лишние пробелы исчезают сами.
//
// char.IsLetterOrDigit понимает Unicode (кириллица тоже буквы), а проверка
// диапазона 'a'..'z' нет. Для "гласных" в задаче сознательно только латиница.
//
// Array.Reverse, а не array.Reverse(): в C# 14 вызов у массива превращается
// в MemoryExtensions.Reverse(Span) и ничего не возвращает.
// ============================================================================

public static class TextUtils
{
    public static bool IsPalindrome(string text)
    {
        ArgumentNullException.ThrowIfNull(text);

        var left = 0;
        var right = text.Length - 1;
        while (left < right)
        {
            if (!char.IsLetterOrDigit(text[left])) { left++; continue; }
            if (!char.IsLetterOrDigit(text[right])) { right--; continue; }
            if (char.ToLowerInvariant(text[left]) != char.ToLowerInvariant(text[right])) return false;
            left++;
            right--;
        }

        return true;
    }

    public static string ReverseWords(string text)
    {
        ArgumentNullException.ThrowIfNull(text);

        var words = text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
        Array.Reverse(words);
        return string.Join(' ', words);
    }

    public static int CountVowels(string text)
    {
        ArgumentNullException.ThrowIfNull(text);

        var count = 0;
        foreach (var c in text)
        {
            if ("aeiouAEIOU".Contains(c)) count++;
        }

        return count;
    }
}
