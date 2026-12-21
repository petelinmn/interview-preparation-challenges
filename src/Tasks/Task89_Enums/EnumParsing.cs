namespace Tasks.Task89_Enums;

// ============================================================================
// Задача 89: enum: разбор строк, проверка значений
// ============================================================================
//
// Ознакомительная задача: enum в C# — это просто число с именами. Любое
// число можно привести к enum, даже «несуществующее».
//
// enum Status { Unknown = 0, Active = 1, Blocked = 2 }
//
// 1. ParseStatus(text)
//    Разбор БЕЗ учёта регистра и с обрезкой пробелов:
//    "active" -> Active, " BLOCKED " -> Blocked.
//    Всё остальное -> Unknown: null, пусто, неизвестное имя, ЧИСЛА ("1", "99",
//    "-1": мы принимаем только имена) и списки ("Active,Blocked").
//    Исключений нет.
// 2. IsValid(status) — определено ли это значение в enum ((Status)42 — нет).
// 3. FromInt(value)  — Status по числу; для неопределённого числа
//    ArgumentOutOfRangeException.
// 4. Names<T>()      — имена членов любого enum в порядке возрастания значений.
//
// Подумай, прежде чем писать:
//   • Что вернёт Enum.TryParse("99", out Status s) — true или false?
//   • Что вернёт Enum.TryParse("Active,Blocked", ...) для enum без [Flags]?
//   • Почему `(Status)42` компилируется и не бросает исключение?
//   • Зачем всегда иметь в enum значение 0 («None/Unknown»)?
//   • Что даёт default(Status)?
//
// Проверка:  dotnet test --filter "FullyQualifiedName~Task89_"
// ============================================================================

public enum Status
{
    Unknown = 0,
    Active = 1,
    Blocked = 2,
}

public static class EnumParsing
{
    public static Status ParseStatus(string? text) => throw new NotImplementedException();

    public static bool IsValid(Status status) => throw new NotImplementedException();

    public static Status FromInt(int value) => throw new NotImplementedException();

    public static IReadOnlyList<string> Names<T>() where T : struct, Enum => throw new NotImplementedException();
}
