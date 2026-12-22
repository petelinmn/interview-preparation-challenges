namespace Tasks.Task51_Anagrams.Solution;

// ============================================================================
// РЕШЕНИЕ задачи 51. Не подглядывай, пока не попробуешь сам :)
// ============================================================================
//
// У анаграмм одинаковое слово после сортировки букв: "eat", "tea", "ate" ->
// "aet". Это ключ словаря "ключ -> группа". Сортировка слова длины k —
// O(k log k), всего O(n * k log k). Альтернатива — ключ из счётчика букв
// (O(k) на слово для небольшого алфавита), но ключ тогда сложнее.
//
// Dictionary не гарантирует порядок перебора (на практике он часто совпадает
// с порядком вставки, пока ничего не удаляли, но полагаться на это нельзя).
// Поэтому порядок групп хранится отдельным списком: группу добавляем в него
// в момент создания.
//
// Группы возвращаются как List<List<string>>: благодаря ковариантности
// IReadOnlyList<out T> это допустимо для IReadOnlyList<IReadOnlyList<string>>.
// ============================================================================

public static class AnagramGroups
{
    public static IReadOnlyList<IReadOnlyList<string>> Group(IEnumerable<string> words)
    {
        ArgumentNullException.ThrowIfNull(words);

        var byKey = new Dictionary<string, List<string>>();
        var groups = new List<List<string>>();

        foreach (var word in words)
        {
            var letters = word.ToCharArray();
            Array.Sort(letters);
            var key = new string(letters);

            if (!byKey.TryGetValue(key, out var group))
            {
                group = [];
                byKey[key] = group;
                groups.Add(group);
            }

            group.Add(word);
        }

        return groups;
    }
}
