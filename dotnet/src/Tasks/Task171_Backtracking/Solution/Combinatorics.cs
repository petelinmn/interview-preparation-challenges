namespace Tasks.Task171_Backtracking.Solution;

// Общий шаблон: выбрать -> рекурсия -> отменить выбор.
// Повторы в перестановках: отсортировать и не брать одинаковый элемент, пока не
// взят его предшественник. CombinationSum: идём по индексу вперёд (start), это
// убирает перестановки. Parentheses: открывать, пока open < n; закрывать, пока
// close < open — тупиковых ветвей нет.

public static class Combinatorics
{
    public static IReadOnlyList<int[]> Subsets(int[] items)
    {
        var result = new List<int[]>();
        var current = new List<int>();
        Visit(0);
        return result;

        void Visit(int start)
        {
            result.Add([.. current]);
            for (var i = start; i < items.Length; i++)
            {
                current.Add(items[i]);
                Visit(i + 1);
                current.RemoveAt(current.Count - 1);
            }
        }
    }

    public static IReadOnlyList<int[]> Permutations(int[] items)
    {
        int[] sorted = [.. items];
        Array.Sort(sorted);
        var used = new bool[sorted.Length];
        var current = new List<int>();
        var result = new List<int[]>();
        Visit();
        return result;

        void Visit()
        {
            if (current.Count == sorted.Length)
            {
                result.Add([.. current]);
                return;
            }

            for (var i = 0; i < sorted.Length; i++)
            {
                if (used[i] || (i > 0 && sorted[i] == sorted[i - 1] && !used[i - 1])) continue;

                used[i] = true;
                current.Add(sorted[i]);
                Visit();
                current.RemoveAt(current.Count - 1);
                used[i] = false;
            }
        }
    }

    public static IReadOnlyList<int[]> CombinationSum(int[] candidates, int target)
    {
        var result = new List<int[]>();
        var current = new List<int>();
        Visit(0, target);
        return result;

        void Visit(int start, int rest)
        {
            if (rest == 0)
            {
                result.Add([.. current]);
                return;
            }

            for (var i = start; i < candidates.Length; i++)
            {
                if (candidates[i] > rest) continue;
                current.Add(candidates[i]);
                Visit(i, rest - candidates[i]);
                current.RemoveAt(current.Count - 1);
            }
        }
    }

    public static IReadOnlyList<string> Parentheses(int n)
    {
        var result = new List<string>();
        var buffer = new char[n * 2];
        Visit(0, 0);
        return result;

        void Visit(int open, int close)
        {
            if (close == n)
            {
                result.Add(new string(buffer));
                return;
            }

            if (open < n)
            {
                buffer[open + close] = '(';
                Visit(open + 1, close);
            }

            if (close < open)
            {
                buffer[open + close] = ')';
                Visit(open, close + 1);
            }
        }
    }
}
