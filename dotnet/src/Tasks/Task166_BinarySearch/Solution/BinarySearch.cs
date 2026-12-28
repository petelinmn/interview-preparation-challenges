namespace Tasks.Task166_BinarySearch.Solution;

// Один шаблон на все случаи: полуинтервал [low, high), ищем первую позицию, где
// предикат стал true. mid = low + (high - low) / 2 не переполняется.
// UpperBound нельзя делать как LowerBound(value + 1): сломается на int.MaxValue.

public static class BinarySearch
{
    public static int LowerBound(int[] items, int value) => First(items, x => x >= value);

    public static int UpperBound(int[] items, int value) => First(items, x => x > value);

    public static int Count(int[] items, int value) => UpperBound(items, value) - LowerBound(items, value);

    private static int First(int[] items, Func<int, bool> predicate)
    {
        var (low, high) = (0, items.Length);
        while (low < high)
        {
            var mid = low + (high - low) / 2;
            if (predicate(items[mid])) high = mid;
            else low = mid + 1;
        }

        return low;
    }
}
