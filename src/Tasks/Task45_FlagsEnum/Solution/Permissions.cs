using System.Numerics;

namespace Tasks.Task45_FlagsEnum.Solution;

// ============================================================================
// РЕШЕНИЕ задачи 45. Не подглядывай, пока не попробуешь сам :)
// ============================================================================
//
// Степени двойки занимают по одному биту, поэтому комбинации не пересекаются:
// Read|Write = 0b011. Если дать флагам значения 1, 2, 3, то 3 == 1|2 и набор
// станет неоднозначным.
//
// Операции: "|" — объединить, "& ~x" — убрать x, "(a & b) == b" — есть все
// биты b, "(a & b) != 0" — есть хотя бы один.
//
// HasFlag делает то же, что "(a & b) == b". До .NET Core 2.1 он упаковывал
// значения и был медленным; сейчас его оптимизирует JIT.
//
// None = 0 нужен для "пусто": без него default(Permissions) — безымянное
// значение, а ToString вернёт "0".
//
// (Permissions)99 компилируется и работает: enum — это просто число.
// Проверка "определено ли": Enum.IsDefined. Для [Flags] нужна своя проверка
// по маске всех флагов.
//
// Admin = Read | Write | Delete — это именованная комбинация; Describe её
// раскрывает, отбирая только флаги с одним установленным битом.
// ============================================================================

[Flags]
public enum Permissions
{
    None = 0,
    Read = 1,
    Write = 2,
    Delete = 4,
    Admin = Read | Write | Delete,
}

public static class PermissionHelper
{
    public static Permissions Grant(Permissions current, Permissions add) => current | add;

    public static Permissions Revoke(Permissions current, Permissions remove) => current & ~remove;

    public static bool Has(Permissions current, Permissions required) => (current & required) == required;

    public static bool HasAny(Permissions current, Permissions any) => (current & any) != Permissions.None;

    public static string Describe(Permissions permissions)
    {
        if (permissions == Permissions.None) return "None";

        var names = Enum.GetValues<Permissions>()
            .Where(flag => BitOperations.PopCount((uint)flag) == 1 && (permissions & flag) == flag)
            .OrderBy(flag => (int)flag)
            .Select(flag => flag.ToString());

        return string.Join(" | ", names);
    }

    public static Permissions Parse(string text)
    {
        ArgumentNullException.ThrowIfNull(text);

        return Enum.TryParse<Permissions>(text, ignoreCase: true, out var result)
            ? result
            : throw new ArgumentException($"Unknown permissions: '{text}'.", nameof(text));
    }
}
