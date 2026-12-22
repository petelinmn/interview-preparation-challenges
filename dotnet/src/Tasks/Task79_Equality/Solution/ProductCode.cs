namespace Tasks.Task79_Equality.Solution;

// ============================================================================
// РЕШЕНИЕ задачи 79. Не подглядывай, пока не попробуешь сам :)
// ============================================================================
//
// Контракт равенства:
//   • a.Equals(b) == b.Equals(a), a.Equals(a) == true, транзитивность;
//   • если a.Equals(b), то a.GetHashCode() == b.GetHashCode().
// Обратное неверно: у разных объектов хеш может совпасть (коллизия).
//
// Словарь и HashSet сначала сравнивают ХЕШИ, чтобы найти корзину, и только потом
// вызывают Equals. Если хеш у «равных» объектов разный, объект просто не
// найдётся: Contains вернёт false для заведомо присутствующего значения.
// Поэтому правило: меняешь Equals — меняй GetHashCode, и берёшь для хеша
// только те поля, что участвуют в равенстве. У нас префикс сравнивается без
// регистра, значит, и хеш считаем от него без регистра:
// StringComparer.OrdinalIgnoreCase.GetHashCode. Если взять string.GetHashCode()
// напрямую, "ab" и "AB" получат разные хеши, и контракт нарушится.
//
// Неизменяемость. Если поле, от которого зависит хеш, поменять после
// добавления в HashSet, объект «потеряется» в старой корзине. Поэтому ключи
// делают immutable (get-only свойства).
//
// Три вида сравнения:
//   • ReferenceEquals(a, b)  — тот же объект в памяти;
//   • a.Equals(b)            — «равны по смыслу» (виртуальный, переопределяем);
//   • a == b                 — оператор: по умолчанию для классов то же, что
//                              ReferenceEquals; для «значимых» типов его
//                              переопределяют и делегируют Equals.
//
// IEquatable<T> нужен, чтобы не упаковывать значения и не приводить типы
// (особенно важно для struct), а коллекции вызывали типизированный Equals.
//
// В операторе == нельзя писать `left == right` (бесконечная рекурсия!) —
// используем ReferenceEquals для проверки null, затем Equals.
// ============================================================================

public sealed class ProductCode : IEquatable<ProductCode>
{
    public ProductCode(string prefix, int number)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(prefix);
        ArgumentOutOfRangeException.ThrowIfNegative(number);

        Prefix = prefix;
        Number = number;
    }

    public string Prefix { get; }

    public int Number { get; }

    public bool Equals(ProductCode? other) =>
        other is not null
        && Number == other.Number
        && string.Equals(Prefix, other.Prefix, StringComparison.OrdinalIgnoreCase);

    public override bool Equals(object? obj) => Equals(obj as ProductCode);

    public override int GetHashCode() =>
        HashCode.Combine(StringComparer.OrdinalIgnoreCase.GetHashCode(Prefix), Number);

    public static bool operator ==(ProductCode? left, ProductCode? right) =>
        ReferenceEquals(left, right) || (left is not null && left.Equals(right));

    public static bool operator !=(ProductCode? left, ProductCode? right) => !(left == right);

    public override string ToString() => $"{Prefix.ToUpperInvariant()}-{Number:D4}";

    public static IReadOnlyList<ProductCode> Distinct(IEnumerable<ProductCode> codes)
    {
        ArgumentNullException.ThrowIfNull(codes);

        var seen = new HashSet<ProductCode>();
        var result = new List<ProductCode>();
        foreach (var code in codes)
            if (seen.Add(code))
                result.Add(code);

        return result;
    }
}
