namespace Tasks.Task57_TopoSort.Solution;

// ============================================================================
// РЕШЕНИЕ задачи 57. Не подглядывай, пока не попробуешь сам :)
// ============================================================================
//
// Алгоритм Кана. Для каждого пакета считаем, от скольких РАЗНЫХ пакетов он
// зависит (входящая степень в графе "зависимость -> зависимый"). Пакеты с
// нулём можно собирать прямо сейчас. Берём один, "собираем" и у всех, кто от
// него зависел, уменьшаем счётчик; те, у кого стало 0, становятся готовыми.
//
// "Готовые" храним в SortedSet с ordinal-компаратором: Min — это
// лексикографически наименьший, добавление и удаление за O(log n). Поэтому
// порядок детерминирован.
//
// Цикл: пакеты внутри цикла никогда не получают нулевую степень, и в конце
// результат оказывается короче множества пакетов. Это и есть проверка цикла.
//
// Повторы в списке зависимостей убираем HashSet-ом, иначе счётчик не дойдёт
// до нуля. Самозависимость "a -> a" — тоже цикл (степень 1 никогда не
// обнулится).
//
// Альтернатива — DFS с тремя цветами; она находит и сам цикл, но порядок
// "наименьший лексикографически" через неё получить сложнее.
// ============================================================================

public static class DependencyResolver
{
    public static IReadOnlyList<string> Resolve(IReadOnlyDictionary<string, string[]> dependencies)
    {
        ArgumentNullException.ThrowIfNull(dependencies);

        var requires = new Dictionary<string, HashSet<string>>();     // пакет -> его зависимости
        var dependents = new Dictionary<string, List<string>>();      // зависимость -> кто от неё зависит

        foreach (var (package, deps) in dependencies)
        {
            requires.TryAdd(package, []);
            foreach (var dependency in deps)
            {
                requires.TryAdd(dependency, []);
                if (requires[package].Add(dependency))
                {
                    if (!dependents.TryGetValue(dependency, out var list))
                        dependents[dependency] = list = [];
                    list.Add(package);
                }
            }
        }

        var remaining = requires.ToDictionary(pair => pair.Key, pair => pair.Value.Count);
        var ready = new SortedSet<string>(
            remaining.Where(pair => pair.Value == 0).Select(pair => pair.Key),
            StringComparer.Ordinal);
        var order = new List<string>(remaining.Count);

        while (ready.Count > 0)
        {
            var next = ready.Min!;
            ready.Remove(next);
            order.Add(next);

            if (!dependents.TryGetValue(next, out var users)) continue;

            foreach (var user in users)
            {
                if (--remaining[user] == 0) ready.Add(user);
            }
        }

        if (order.Count != remaining.Count)
            throw new InvalidOperationException("Dependency cycle detected.");

        return order;
    }
}
