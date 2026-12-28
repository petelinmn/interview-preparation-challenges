namespace Tasks.Task167_RotatedSearch.Solution;

// В любой момент хотя бы одна половина [low, mid] или [mid, high] отсортирована.
// Для минимума сравниваем mid с правым краем. Для поиска проверяем, попадает ли
// value в отсортированную половину.

public static class RotatedSearch
{
    public static int Min(int[] items)
    {
        if (items.Length == 0) throw new ArgumentException("Пустой массив", nameof(items));

        var (low, high) = (0, items.Length - 1);
        while (low < high)
        {
            var mid = low + (high - low) / 2;
            if (items[mid] > items[high]) low = mid + 1;
            else high = mid;
        }

        return items[low];
    }

    public static int IndexOf(int[] items, int value)
    {
        var (low, high) = (0, items.Length - 1);
        while (low <= high)
        {
            var mid = low + (high - low) / 2;
            if (items[mid] == value) return mid;

            if (items[low] <= items[mid])
            {
                if (items[low] <= value && value < items[mid]) high = mid - 1;
                else low = mid + 1;
            }
            else
            {
                if (items[mid] < value && value <= items[high]) low = mid + 1;
                else high = mid - 1;
            }
        }

        return -1;
    }
}
