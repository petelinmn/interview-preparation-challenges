namespace Tasks.Task169_CoinChange.Solution;

// Жадный алгоритм неверен: для монет {1,3,4} и суммы 6 он даст 4+1+1.
// best[s] = 1 + min(best[s - coin]). В Ways внешний цикл по монетам: тогда
// считаются сочетания, а если поменять циклы местами — перестановки.
// Время O(amount * coins), память O(amount).

public static class CoinChange
{
    public static int MinCoins(int[] coins, int amount)
    {
        var best = new int[amount + 1];
        Array.Fill(best, int.MaxValue);
        best[0] = 0;

        for (var sum = 1; sum <= amount; sum++)
            foreach (var coin in coins)
                if (coin <= sum && best[sum - coin] != int.MaxValue)
                    best[sum] = Math.Min(best[sum], best[sum - coin] + 1);

        return best[amount] == int.MaxValue ? -1 : best[amount];
    }

    public static long Ways(int[] coins, int amount)
    {
        var ways = new long[amount + 1];
        ways[0] = 1;
        foreach (var coin in coins)
            for (var sum = coin; sum <= amount; sum++)
                ways[sum] += ways[sum - coin];

        return ways[amount];
    }
}
