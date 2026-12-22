namespace Tasks.InterviewTasks.Task127_RecentlyViewed.Solution;

// ============================================================================
// РЕШЕНИЕ задачи 127. Не подглядывай, пока не попробуешь сам :)
// ============================================================================
//
// Вопросы интервьюеру:
//   • Сколько пользователей? Миллион пользователей по 10 строк — это
//     сотни мегабайт. Тогда нужно вытеснение неактивных пользователей
//     или внешнее хранилище (Redis: LREM + LPUSH + LTRIM).
//   • Серверов несколько? Тогда память одного сервера не подходит:
//     пользователь попадёт на другой сервер и увидит другой список.
//   • Анонимные пользователи? Ключом может быть id сессии.
//
// Структура. Для capacity = 10 хватает List<string>, свежий — в начале.
// Remove + Insert(0) стоят O(capacity), то есть десяток операций.
// Это быстрее и проще связного списка со словарём. Для больших capacity
// нужна структура LRU-кэша: словарь «товар -> узел» и LinkedList
// (задача 1), тогда всё за O(1).
//
// Копия в Get. Если отдать внутренний List, вызывающий будет перебирать
// его, пока другой поток делает Add: InvalidOperationException
// «коллекция изменилась» или просто неверные данные. ToArray под lock
// даёт снимок, который больше никто не трогает.
//
// Один lock. Все операции — микросекунды работы с памятью, внутри нет
// ввода-вывода. Один lock здесь проще всего, и узким местом он не будет.
// Если станет — можно разбить на N lock'ов по userId % N.
//
// Пустые списки удаляются: иначе после Remove словарь хранил бы записи
// без товаров.
//
// Что обычно спрашивают дальше:
//   • Вытеснение неактивных пользователей (LRU по пользователям или TTL).
//   • Перенос в Redis и атомарность «удалить + добавить + обрезать»
//     (MULTI или Lua-скрипт).
// ============================================================================

public class RecentlyViewed
{
    private readonly int _capacity;
    private readonly Dictionary<long, List<string>> _views = new();
    private readonly object _sync = new();

    public RecentlyViewed(int capacity = 10)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(capacity, 1);
        _capacity = capacity;
    }

    public int TrackedUsers
    {
        get { lock (_sync) return _views.Count; }
    }

    public void Add(long userId, string productId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(productId);

        lock (_sync)
        {
            if (!_views.TryGetValue(userId, out var list))
                _views[userId] = list = new List<string>(_capacity);

            list.Remove(productId);
            list.Insert(0, productId);
            if (list.Count > _capacity)
                list.RemoveAt(list.Count - 1);
        }
    }

    public IReadOnlyList<string> Get(long userId, int count)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(count, 1);

        lock (_sync)
        {
            if (!_views.TryGetValue(userId, out var list))
                return [];
            return list.Take(count).ToArray();
        }
    }

    public void Remove(long userId, string productId)
    {
        lock (_sync)
        {
            if (!_views.TryGetValue(userId, out var list))
                return;
            list.Remove(productId);
            if (list.Count == 0)
                _views.Remove(userId);
        }
    }
}
