namespace Tasks.Task168_ShipCapacity.Solution;

// Если судна грузоподъёмности c хватает, то хватит и большего. Монотонность
// позволяет искать ответ бинарным поиском между max(weights) и sum(weights).
// Проверка одного c жадная, O(n). Всего O(n log sum).

public static class ShipCapacity
{
    public static long Minimal(int[] weights, int days)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(days, 1);

        long low = 0, high = 0;
        foreach (var weight in weights)
        {
            low = Math.Max(low, weight);
            high += weight;
        }

        while (low < high)
        {
            var mid = low + (high - low) / 2;
            if (DaysNeeded(weights, mid) <= days) high = mid;
            else low = mid + 1;
        }

        return low;
    }

    private static int DaysNeeded(int[] weights, long capacity)
    {
        var days = 1;
        long load = 0;
        foreach (var weight in weights)
        {
            if (load + weight > capacity)
            {
                days++;
                load = 0;
            }

            load += weight;
        }

        return days;
    }
}
