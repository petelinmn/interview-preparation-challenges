namespace Tasks.Task89_Enums.Solution;

// ============================================================================
// РЕШЕНИЕ задачи 89. Не подглядывай, пока не попробуешь сам :)
// ============================================================================
//
// enum — «обёртка» над целым числом (по умолчанию int). Компилятор не
// проверяет, что число соответствует какому-то имени: (Status)42 валидно и
// даёт «несуществующее» значение. Так же из JSON, БД или чужого API
// может прийти любое число. Поэтому значения извне проверяем
// (Enum.IsDefined или свой метод), особенно перед switch без default.
//
// Enum.TryParse подводные камни (поэтому не доверяем ему слепо):
//   • "99" -> true, результат (Status)99: числовые строки принимаются
//     даже если такого члена нет;
//   • "1" -> Active: строку-число тоже превращает в значение;
//   • "Active,Blocked" -> true и значение 3 даже для enum БЕЗ [Flags]:
//     запятая трактуется как перечисление битов.
// Отсюда схема: отбрасываем цифры/запятые заранее, парсим, и в конце ещё
// раз проверяем IsDefined.
//
// default(Status) == 0. Поэтому значение 0 стоит делать осмысленным
// («Unknown»/«None»): неинициализированное поле или массив из enum окажется
// именно в нём. Если нулевого члена нет, `default` даст «несуществующее»
// значение.
//
// Enum.GetNames<T>() (.NET 5+) возвращает имена в порядке возрастания
// значений; при одинаковых значениях (синонимы) порядок не определён.
// Для разбора без аллокаций и рефлексии на горячих путях применяют
// source generators (например, NetEscapades.EnumGenerators).
// ============================================================================

public enum Status
{
    Unknown = 0,
    Active = 1,
    Blocked = 2,
}

public static class EnumParsing
{
    public static Status ParseStatus(string? text)
    {
        if (string.IsNullOrWhiteSpace(text)) return Status.Unknown;

        var trimmed = text.Trim();
        if (trimmed.Contains(',') || char.IsDigit(trimmed[0]) || trimmed[0] is '-' or '+')
            return Status.Unknown;

        return Enum.TryParse(trimmed, ignoreCase: true, out Status status) && IsValid(status)
            ? status
            : Status.Unknown;
    }

    public static bool IsValid(Status status) => Enum.IsDefined(status);

    public static Status FromInt(int value)
    {
        var status = (Status)value;
        if (!IsValid(status))
            throw new ArgumentOutOfRangeException(nameof(value), value, $"Нет значения {value} в {nameof(Status)}.");

        return status;
    }

    public static IReadOnlyList<string> Names<T>() where T : struct, Enum => Enum.GetNames<T>();
}
