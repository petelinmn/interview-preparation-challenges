namespace Tasks.Task30_Strings;

// ============================================================================
// Задача 30: основы работы со строками
// ============================================================================
//
// Ознакомительная задача: string, char, Split/Join, цикл по символам.
//
// Требования:
//   1. IsPalindrome — читается одинаково слева направо и справа налево.
//      Регистр и все символы, кроме букв и цифр, игнорируются.
//      Пустая строка — палиндром.
//   2. ReverseWords — слова в обратном порядке. Слова разделены любым числом
//      пробельных символов; в результате между словами ровно один пробел,
//      по краям пробелов нет. "  one   two " -> "two one".
//   3. CountVowels — число латинских гласных (a, e, i, o, u) в любом регистре.
//   4. null -> ArgumentNullException во всех методах.
//
// Подумай, прежде чем писать:
//   • Почему строки в .NET неизменяемы и что это значит для "s += c" в цикле?
//   • Чем string.Split(' ') отличается от Split с RemoveEmptyEntries?
//   • char.IsLetterOrDigit или проверка диапазона 'a'..'z'? Что с кириллицей?
//
// Проверка:  dotnet test --filter "FullyQualifiedName~Task30_"
//
// Подсказка: IsPalindrome можно написать без новых строк, двумя индексами.
// ============================================================================

public static class TextUtils
{
    private static char[] _vowels = ['a', 'e', 'i', 'o', 'u', 'A', 'E', 'I', 'O', 'U'];
    
    public static bool IsPalindrome(string text) => Filter(text, false) == ReverseWords(text);

    public static string ReverseWords(string text) => Filter(text, true);

    public static int CountVowels(string text) => text.ToCharArray().Count(i => _vowels.Contains(i));

    private static string Filter(string text, bool reverse)
    {
        var arr = text.ToCharArray().Where(i => (i >= 'a' && i <= 'z') || (i >= 'A' && i <= 'Z'));
        if (reverse) arr = arr.Reverse();
        var result = string.Join("", arr).ToLower();
        return result;
    }
}
