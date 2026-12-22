namespace Tasks.Task34_NullHandling;

// ============================================================================
// Задача 34: null и операторы ?. ?? ??=
// ============================================================================
//
// Ознакомительная задача: nullable reference types, null-conditional,
// null-coalescing, "??=", string.IsNullOrWhiteSpace.
//
// Требования:
//   1. DisplayName(user) — user.Name; если user == null, Name == null или
//      пустое/из пробелов — "Anonymous".
//   2. CityOrUnknown(user) — user.Address.City; если на любом шаге null — "unknown".
//   3. FirstNonEmpty(values) — первое значение, которое не null и не из одних
//      пробелов; если такого нет — пустая строка.
//   4. GetOrCreateList(map, key) — список по ключу. Если ключа нет или значение
//      null, создаёт пустой список, кладёт в словарь и возвращает его.
//      Повторный вызов возвращает тот же список.
//
// Подумай, прежде чем писать:
//   • Что делает "a?.b?.c" и какого типа результат (для int-поля)?
//   • Чем "??" отличается от "??=" и от тернарного оператора?
//   • Зачем нужны nullable reference types, если рантайм про них не знает?
//   • Что значит "!" (null-forgiving) и чем он опасен?
//
// Проверка:  dotnet test --filter "FullyQualifiedName~Task34_"
// ============================================================================

public sealed record Address(string? City);

public sealed record User(string? Name, Address? Address);

public static class NullSafe
{
    public static string DisplayName(User? user) => throw new NotImplementedException();

    public static string CityOrUnknown(User? user) => throw new NotImplementedException();

    public static string FirstNonEmpty(params string?[] values) => throw new NotImplementedException();

    public static List<string> GetOrCreateList(Dictionary<string, List<string>?> map, string key) =>
        throw new NotImplementedException();
}
