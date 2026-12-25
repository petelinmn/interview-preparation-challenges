namespace Tasks.Task143_Leaderboard;

// ============================================================================
// Задача 143: таблица лидеров на SortedSet
// ============================================================================
//
// Контекст. Игра хранит очки игроков. Нужно быстро обновлять очки и
// показывать топ.
//
// Требования:
//   1. Update(player, score) — задаёт игроку очки (заменяет прежние).
//      player null или пустой -> ArgumentException.
//   2. Top(n) — n лучших: по очкам по убыванию, при равных очках по имени
//      по возрастанию (порядковое сравнение, StringComparison.Ordinal).
//      n <= 0 -> пустой список; n больше размера -> все игроки.
//   3. Rank(player) — место игрока, начиная с 1 (порядок как в Top), либо
//      null, если игрока нет. Места уникальны: равные очки различаются именем.
//   4. Remove(player) — true, если игрок был.
//   5. Count — число игроков.
//   6. Update и Remove не должны перебирать всех игроков (O(log n)).
//
// Подумай, прежде чем писать:
//   • SortedSet<T> упорядочен по компаратору. Что делает компаратор, если он
//     возвращает 0 для двух разных игроков? (Элемент не добавится.)
//   • Как обновить очки игрока, если в SortedSet ключ — это пара (очки, имя)?
//     Что нужно знать про старую пару и откуда её взять?
//   • Зачем нужен Dictionary рядом с SortedSet?
//
// Проверка:  dotnet test --filter "FullyQualifiedName~Task143_"
//
// Подсказки (читай по одной):
//   1. Dictionary<string, int> хранит текущие очки, SortedSet<(int Score,
//      string Player)> с собственным компаратором хранит порядок.
//   2. Update: удали старую пару из множества (если была), добавь новую.
//   3. Rank через GetViewBetween(...).Count — O(k); для O(log n) нужно
//      дерево с размерами поддеревьев, в BCL его нет. Здесь O(n) допустимо.
// ============================================================================

public sealed class Leaderboard
{
    public int Count => throw new NotImplementedException();

    public void Update(string player, int score) => throw new NotImplementedException();

    public bool Remove(string player) => throw new NotImplementedException();

    public IReadOnlyList<(string Player, int Score)> Top(int n) => throw new NotImplementedException();

    public int? Rank(string player) => throw new NotImplementedException();
}
