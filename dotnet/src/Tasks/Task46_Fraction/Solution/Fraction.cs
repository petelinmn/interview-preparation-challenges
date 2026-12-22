using System.Globalization;

namespace Tasks.Task46_Fraction.Solution;

// ============================================================================
// РЕШЕНИЕ задачи 46. Не подглядывай, пока не попробуешь сам :)
// ============================================================================
//
// struct — значимый тип: лежит прямо в переменной/поле/массиве, копируется
// при присваивании, не бывает null и не создаёт нагрузки на GC. Хорош для
// маленьких неизменяемых значений. Изменяемая структура опасна: изменение
// копии (например, из foreach или свойства) не меняет оригинал.
//
// Equals и GetHashCode должны быть согласованы: равные значения обязаны иметь
// равные хеши, иначе Dictionary/HashSet не найдут ключ. Нормализация
// (сокращение дроби) даёт этот инвариант: 1/2 и 2/4 хранятся одинаково.
//
// default(Fraction): поля обнуляются, то есть знаменатель 0. Поэтому
// Denominator хранится как "знаменатель - 1": нулевое поле означает 1.
// Так значение по умолчанию автоматически равно 0/1, без ветвлений.
//
// Сравнение по перекрёстному умножению (a/b < c/d <=> a*d < c*b при b,d > 0).
// Переполнение long здесь не обрабатывается; для настоящей библиотеки
// использовали бы checked или BigInteger.
//
// "implicit operator" разрешает "Fraction f = 3;" и "f + 1". Неявные
// преобразования допустимы, только если ничего не теряют.
// ============================================================================

public readonly struct Fraction : IEquatable<Fraction>, IComparable<Fraction>
{
    private readonly long _numerator;
    private readonly long _denominatorMinusOne; // 0 у default(Fraction): знаменатель 1

    public Fraction(long numerator, long denominator = 1)
    {
        if (denominator == 0)
            throw new ArgumentException("Denominator cannot be zero.", nameof(denominator));

        if (denominator < 0)
        {
            numerator = -numerator;
            denominator = -denominator;
        }

        var gcd = Gcd(Math.Abs(numerator), denominator); // для нуля НОД равен знаменателю: 0/d -> 0/1
        _numerator = numerator / gcd;
        _denominatorMinusOne = denominator / gcd - 1;
    }

    public long Numerator => _numerator;

    public long Denominator => _denominatorMinusOne + 1;

    public static Fraction operator +(Fraction a, Fraction b) =>
        new(a.Numerator * b.Denominator + b.Numerator * a.Denominator, a.Denominator * b.Denominator);

    public static Fraction operator -(Fraction a, Fraction b) =>
        new(a.Numerator * b.Denominator - b.Numerator * a.Denominator, a.Denominator * b.Denominator);

    public static Fraction operator *(Fraction a, Fraction b) =>
        new(a.Numerator * b.Numerator, a.Denominator * b.Denominator);

    public static Fraction operator /(Fraction a, Fraction b)
    {
        if (b.Numerator == 0) throw new DivideByZeroException();
        return new(a.Numerator * b.Denominator, a.Denominator * b.Numerator);
    }

    public static bool operator ==(Fraction a, Fraction b) => a.Equals(b);

    public static bool operator !=(Fraction a, Fraction b) => !a.Equals(b);

    public static bool operator <(Fraction a, Fraction b) => a.CompareTo(b) < 0;

    public static bool operator >(Fraction a, Fraction b) => a.CompareTo(b) > 0;

    public static bool operator <=(Fraction a, Fraction b) => a.CompareTo(b) <= 0;

    public static bool operator >=(Fraction a, Fraction b) => a.CompareTo(b) >= 0;

    public static implicit operator Fraction(long value) => new(value);

    public bool Equals(Fraction other) =>
        Numerator == other.Numerator && Denominator == other.Denominator;

    public override bool Equals(object? obj) => obj is Fraction other && Equals(other);

    public override int GetHashCode() => HashCode.Combine(Numerator, Denominator);

    public int CompareTo(Fraction other) =>
        (Numerator * other.Denominator).CompareTo(other.Numerator * Denominator);

    public override string ToString() =>
        Denominator == 1
            ? Numerator.ToString(CultureInfo.InvariantCulture)
            : string.Create(CultureInfo.InvariantCulture, $"{Numerator}/{Denominator}");

    private static long Gcd(long a, long b)
    {
        while (b != 0)
            (a, b) = (b, a % b);
        return a;
    }
}
