namespace Tasks.Task46_Fraction;

// ============================================================================
// Задача 46: struct с перегрузкой операторов — дробь
// ============================================================================
//
// Ознакомительная задача: readonly struct, перегрузка операторов,
// IEquatable<T>, IComparable<T>, GetHashCode, неявное приведение.
//
// Требования к Fraction:
//   1. Fraction(numerator, denominator = 1) — всегда в нормальной форме:
//      сокращена (2/4 -> 1/2), знаменатель положительный (1/-2 -> -1/2),
//      ноль — 0/1. Знаменатель 0 -> ArgumentException.
//   2. Операторы + - * /. Деление на нулевую дробь -> DivideByZeroException.
//   3. == != < > <= >=, Equals, GetHashCode, CompareTo. 1/2 == 2/4, и они
//      дают одинаковый хеш-код (годятся как ключ словаря и в HashSet).
//   4. ToString(): "3/4", "-1/2", а целые — просто "2" (не "2/1").
//   5. Неявное приведение из long: Fraction f = 3; -> 3/1.
//   6. default(Fraction) — это 0/1, а не сломанная дробь с нулевым знаменателем.
//
// Подумай, прежде чем писать:
//   • Чем struct отличается от class: где лежит, как копируется, что с null?
//   • Зачем readonly struct и почему изменяемые структуры опасны?
//   • Почему при переопределении Equals обязательно переопределяют GetHashCode?
//   • Как сделать так, чтобы default(Fraction) был валидным? (Значение по
//     умолчанию — все поля нули.)
//   • Алгоритм Евклида для НОД.
//
// Проверка:  dotnet test --filter "FullyQualifiedName~Task46_"
// ============================================================================

public readonly struct Fraction : IEquatable<Fraction>, IComparable<Fraction>
{
    public Fraction(long numerator, long denominator = 1) => throw new NotImplementedException();

    public long Numerator => throw new NotImplementedException();

    public long Denominator => throw new NotImplementedException();

    public static Fraction operator +(Fraction a, Fraction b) => throw new NotImplementedException();

    public static Fraction operator -(Fraction a, Fraction b) => throw new NotImplementedException();

    public static Fraction operator *(Fraction a, Fraction b) => throw new NotImplementedException();

    public static Fraction operator /(Fraction a, Fraction b) => throw new NotImplementedException();

    public static bool operator ==(Fraction a, Fraction b) => throw new NotImplementedException();

    public static bool operator !=(Fraction a, Fraction b) => throw new NotImplementedException();

    public static bool operator <(Fraction a, Fraction b) => throw new NotImplementedException();

    public static bool operator >(Fraction a, Fraction b) => throw new NotImplementedException();

    public static bool operator <=(Fraction a, Fraction b) => throw new NotImplementedException();

    public static bool operator >=(Fraction a, Fraction b) => throw new NotImplementedException();

    public static implicit operator Fraction(long value) => throw new NotImplementedException();

    public bool Equals(Fraction other) => throw new NotImplementedException();

    public override bool Equals(object? obj) => throw new NotImplementedException();

    public override int GetHashCode() => throw new NotImplementedException();

    public int CompareTo(Fraction other) => throw new NotImplementedException();

    public override string ToString() => throw new NotImplementedException();
}
