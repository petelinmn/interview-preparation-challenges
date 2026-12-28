namespace Tasks.Task170_Sequences.Solution;

// LIS: tails[len] — минимальный хвост подпоследовательности длины len+1; массив
// отсортирован, поэтому позиция ищется бинарным поиском.
// EditDistance: достаточно одной строки таблицы, O(n*m) времени, O(m) памяти.
// MaxRob: либо берём текущий (плюс лучший до предыдущего), либо нет.

public static class SequenceDp
{
    public static int LongestIncreasing(int[] items)
    {
        var tails = new List<int>();
        foreach (var item in items)
        {
            var index = tails.BinarySearch(item);
            if (index < 0) index = ~index;

            if (index == tails.Count) tails.Add(item);
            else tails[index] = item;
        }

        return tails.Count;
    }

    public static int EditDistance(string a, string b)
    {
        var row = Enumerable.Range(0, b.Length + 1).ToArray();
        for (var i = 1; i <= a.Length; i++)
        {
            var diagonal = row[0];
            row[0] = i;
            for (var j = 1; j <= b.Length; j++)
            {
                var replace = diagonal + (a[i - 1] == b[j - 1] ? 0 : 1);
                diagonal = row[j];
                row[j] = Math.Min(replace, Math.Min(row[j], row[j - 1]) + 1);
            }
        }

        return row[b.Length];
    }

    public static int MaxRob(int[] items)
    {
        var (previous, best) = (0, 0);
        foreach (var item in items)
            (previous, best) = (best, Math.Max(best, previous + item));

        return best;
    }
}
