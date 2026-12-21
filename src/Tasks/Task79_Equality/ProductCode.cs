namespace Tasks.Task79_Equality;

// ============================================================================
// Задача 79: Равенство объектов (Equals, GetHashCode, ==)
// ============================================================================
//
// Ознакомительная задача: тема, на которой «плывут» чаще всего. Реализуй
// тип-значение «по смыслу» ProductCode, который работает как ключ словаря.
//
// ProductCode(prefix, number):
//   1. prefix — не пустой и не из одних пробелов, иначе ArgumentException
//      (null -> ArgumentNullException); number >= 0, иначе
//      ArgumentOutOfRangeException. Свойства Prefix и Number — только чтение.
//   2. Два кода равны, если равны номера, а префиксы совпадают БЕЗ УЧЁТА
//      РЕГИСТРА (культуру не учитывать): "ab"/12 равен "AB"/12.
//   3. Реализуй IEquatable<ProductCode>, переопределения Equals(object?) и
//      GetHashCode, операторы == и != (с поддержкой null с обеих сторон).
//      Равные объекты ОБЯЗАНЫ давать одинаковый хеш.
//   4. ToString() -> "AB-0012" (префикс в верхнем регистре, номер минимум
//      из 4 цифр).
//   5. ProductCode.Distinct(codes) — уникальные коды в порядке первого
//      появления.
//
// Подумай, прежде чем писать:
//   • Какой контракт между Equals и GetHashCode? Что сломается в
//     Dictionary/HashSet, если его нарушить?
//   • Почему тип лучше сделать неизменяемым, если он используется как ключ?
//   • Чем отличаются `a == b`, `a.Equals(b)` и ReferenceEquals(a, b)?
//   • Зачем отдельный Equals(ProductCode?) рядом с Equals(object?)?
//
// Проверка:  dotnet test --filter "FullyQualifiedName~Task79_"
// ============================================================================

public sealed class ProductCode : IEquatable<ProductCode>
{
    public ProductCode(string prefix, int number) => throw new NotImplementedException();

    public string Prefix => throw new NotImplementedException();

    public int Number => throw new NotImplementedException();

    public bool Equals(ProductCode? other) => throw new NotImplementedException();

    public override bool Equals(object? obj) => throw new NotImplementedException();

    public override int GetHashCode() => throw new NotImplementedException();

    public static bool operator ==(ProductCode? left, ProductCode? right) => throw new NotImplementedException();

    public static bool operator !=(ProductCode? left, ProductCode? right) => throw new NotImplementedException();

    public override string ToString() => throw new NotImplementedException();

    public static IReadOnlyList<ProductCode> Distinct(IEnumerable<ProductCode> codes) =>
        throw new NotImplementedException();
}
