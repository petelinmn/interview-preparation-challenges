namespace Tasks.Task143_Leaderboard.Solution;

// ============================================================================
// РЕШЕНИЕ задачи 143. Не подглядывай, пока не попробуешь сам :)
// ============================================================================
//
// SortedSet<T> считает два элемента одинаковыми, если компаратор вернул 0, и
// второй не добавляет. Поэтому ключ — пара (очки, имя), а сравнение
// сначала по очкам (по убыванию), затем по имени: разные игроки никогда не
// дают 0. Чтобы обновить очки, нужно знать СТАРУЮ пару, иначе её не найти в
// дереве: для этого рядом лежит Dictionary<имя, очки>.
//
// Update/Remove — O(log n). Top — первые n элементов по порядку (O(n)).
// Rank — O(n): в BCL у SortedSet нет операции «сколько элементов левее».
// ============================================================================

public sealed class Leaderboard
{
    private sealed class ScoreOrder : IComparer<(int Score, string Player)>
    {
        public int Compare((int Score, string Player) x, (int Score, string Player) y)
        {
            var byScore = y.Score.CompareTo(x.Score);
            return byScore != 0 ? byScore : string.CompareOrdinal(x.Player, y.Player);
        }
    }

    private readonly Dictionary<string, int> _scores = new(StringComparer.Ordinal);
    private readonly SortedSet<(int Score, string Player)> _order = new(new ScoreOrder());

    public int Count => _scores.Count;

    public void Update(string player, int score)
    {
        if (string.IsNullOrEmpty(player))
            throw new ArgumentException("Имя игрока обязательно", nameof(player));

        if (_scores.TryGetValue(player, out var old))
            _order.Remove((old, player));
        _scores[player] = score;
        _order.Add((score, player));
    }

    public bool Remove(string player)
    {
        if (player is null || !_scores.Remove(player, out var old))
            return false;
        _order.Remove((old, player));
        return true;
    }

    public IReadOnlyList<(string Player, int Score)> Top(int n) =>
        n <= 0 ? [] : _order.Take(n).Select(e => (e.Player, e.Score)).ToList();

    public int? Rank(string player)
    {
        if (player is null || !_scores.TryGetValue(player, out var score))
            return null;
        return _order.GetViewBetween(_order.Min, (score, player)).Count;
    }
}
