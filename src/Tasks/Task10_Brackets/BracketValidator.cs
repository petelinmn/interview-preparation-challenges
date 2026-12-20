namespace Tasks.Task10_Brackets;

// ============================================================================
// Задача 10: проверка скобок
// ============================================================================
//
// Контекст. Редактор шаблонов подсвечивает ошибку в выражении вида
// "{ items[(i + 1)] }". Нужно проверить, что скобки сбалансированы,
// и показать, где первая ошибка.
//
// Скобки трёх видов: (), [], {}. Все остальные символы игнорируются.
//
// Требования:
//   1. IsBalanced(text) — true, если каждая открывающая скобка закрыта
//      скобкой того же вида и в правильном порядке:
//        "([]{})" — да;  "([)]" — нет;  ")(" — нет;  "" — да.
//   2. FindFirstError(text) — индекс первой ошибки или -1, если ошибок нет:
//        • закрывающая скобка, которой нечего закрывать, или не того вида —
//          её индекс:  "(]" -> 1,  "a)" -> 1;
//        • текст кончился, а открытые скобки остались — индекс самой ЛЕВОЙ
//          незакрытой:  "x((" -> 1,  "(()" -> 0.
//   3. text == null -> ArgumentNullException.
//   4. O(n) по времени. Должно работать на строке из миллиона вложенных
//      скобок (без рекурсии — иначе StackOverflowException).
//
// Подумай, прежде чем писать:
//   • Почему одного счётчика "открыто минус закрыто" мало? (Пример "([)]".)
//   • Какую структуру данных подсказывает "последней открылась — первой закрывается"?
//   • Что хранить в стеке, чтобы ответить на п. 2: символ или индекс?
//
// Проверка:  dotnet test --filter "FullyQualifiedName~Task10"
//
// Подсказки, если застрянешь (читай по одной):
//   1. Stack<int> с индексами открывающих скобок: символ всегда можно взять как text[index].
//   2. Самая левая незакрытая скобка — это ДНО стека, а не вершина.
// ============================================================================

public static class BracketValidator
{
    public static bool IsBalanced(string text)
    {
        return Check(text) == -1;
    }

    public static int FindFirstError(string text)
    {
        return Check(text);
    }

    private static Dictionary<char, char> _map = new Dictionary<char, char>()
    {
        { ']', '[' },
        { ')', '(' },
        { '}', '{' }
    };

    private static int Check(string text)
    {
        //"{ items[(i + 1)] }"
        var stack = new Stack<char>();

        var index = -1;
        var openBrackets = _map.Values;
        foreach (var c in text)
        {
            index++;
            if (_map.TryGetValue(c, out var openBracket))
            {
                if (stack.Count == 0) return index;

                var storedOpenBracket = stack.Pop();
                if (openBracket != storedOpenBracket) return index;

                continue;
            }

            if (openBrackets.Contains(c))
            {
                stack.Push(c);
                continue;
            }

            


            
        }

        if (stack.Count > 0) return index;
        
        return -1;
    }
}
