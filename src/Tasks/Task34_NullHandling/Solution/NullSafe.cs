namespace Tasks.Task34_NullHandling.Solution;

// ============================================================================
// РЕШЕНИЕ задачи 34. Не подглядывай, пока не попробуешь сам :)
// ============================================================================
//
// "user?.Address?.City" — цепочка прерывается на первом null и даёт null
// (для значимого типа результат становится Nullable: int? вместо int).
//
// "a ?? b" — b, только если a == null. "a ??= b" — присвоить b, только если
// a == null. Тернарный оператор проверяет произвольное условие.
//
// Nullable reference types — только подсказки компилятора, в рантайме их нет:
// "string" всё равно может оказаться null. Оператор "!" говорит компилятору
// "поверь, здесь не null" и ничего не проверяет.
//
// Пустую строку "??" не заменяет: "" — это не null. Поэтому для имени
// используем IsNullOrWhiteSpace.
// ============================================================================

public sealed record Address(string? City);

public sealed record User(string? Name, Address? Address);

public static class NullSafe
{
    public static string DisplayName(User? user)
    {
        var name = user?.Name;
        return string.IsNullOrWhiteSpace(name) ? "Anonymous" : name;
    }

    public static string CityOrUnknown(User? user) => user?.Address?.City ?? "unknown";

    public static string FirstNonEmpty(params string?[] values)
    {
        foreach (var value in values)
        {
            if (!string.IsNullOrWhiteSpace(value)) return value;
        }

        return string.Empty;
    }

    public static List<string> GetOrCreateList(Dictionary<string, List<string>?> map, string key)
    {
        map.TryGetValue(key, out var list);
        list ??= [];
        map[key] = list;
        return list;
    }
}
