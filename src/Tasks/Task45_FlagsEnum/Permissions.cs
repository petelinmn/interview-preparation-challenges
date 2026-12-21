namespace Tasks.Task45_FlagsEnum;

// ============================================================================
// Задача 45: enum с [Flags] и битовые операции
// ============================================================================
//
// Ознакомительная задача: перечисления, битовые маски, | & ~, Enum.Parse.
//
// Enum Permissions уже объявлен. Требования к PermissionHelper:
//   1. Grant(current, add) — добавить права.
//   2. Revoke(current, remove) — убрать права (остальные остаются).
//   3. Has(current, required) — есть ли ВСЕ перечисленные права.
//      Has(x, None) == true.
//   4. HasAny(current, any) — есть ли хотя бы одно из перечисленных.
//   5. Describe(p) — "None" для пустого набора, иначе имена одиночных флагов
//      через " | " в порядке возрастания значения. Составное значение Admin
//      раскрывается: Read|Write|Delete -> "Read | Write | Delete".
//   6. Parse(text) — из строки вида "read, write" (регистр не важен).
//      Неизвестное имя -> ArgumentException.
//
// Подумай, прежде чем писать:
//   • Зачем значения флагов — степени двойки?
//   • Чем "(a & b) == b" отличается от "(a & b) != 0"?
//   • Чем Enum.HasFlag отличается от ручной проверки (и зачем он появился)?
//   • Почему у [Flags]-перечисления обязательно нулевое значение None?
//   • Что даст "(Permissions)99" и как проверить, что значение определено?
//
// Проверка:  dotnet test --filter "FullyQualifiedName~Task45_"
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
    public static Permissions Grant(Permissions current, Permissions add) => throw new NotImplementedException();

    public static Permissions Revoke(Permissions current, Permissions remove) => throw new NotImplementedException();

    public static bool Has(Permissions current, Permissions required) => throw new NotImplementedException();

    public static bool HasAny(Permissions current, Permissions any) => throw new NotImplementedException();

    public static string Describe(Permissions permissions) => throw new NotImplementedException();

    public static Permissions Parse(string text) => throw new NotImplementedException();
}
