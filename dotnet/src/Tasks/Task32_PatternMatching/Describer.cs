namespace Tasks.Task32_PatternMatching;

// ============================================================================
// Задача 32: pattern matching и switch-выражения
// ============================================================================
//
// Ознакомительная задача: type pattern, constant/relational/property pattern,
// "when", "or", tuple pattern.
//
// Требования:
//   1. Describe(object?) возвращает:
//        null              -> "nothing"
//        int < 0           -> "negative number"
//        0                 -> "zero"
//        int > 0           -> "positive number"
//        ""                -> "empty string"
//        другая строка     -> "string of length N"
//        bool              -> "yes" / "no"
//        пустая коллекция  -> "empty collection"   (System.Collections.ICollection)
//        другая коллекция  -> "collection of N"
//        всё остальное     -> имя типа (value.GetType().Name)
//   2. ShippingCost(weightKg, country) — стоимость доставки (decimal):
//        US, CA:  до 1 кг включительно 5, до 5 кг включительно 10, иначе 20
//        DE, FR:  до 1 кг включительно 7, до 5 кг включительно 14, иначе 28
//        любая другая страна: 30
//      Отрицательный вес -> ArgumentOutOfRangeException, country == null ->
//      ArgumentNullException.
//   3. FizzBuzz(n): "FizzBuzz" для кратных 15, "Fizz" для кратных 3,
//      "Buzz" для кратных 5, иначе само число строкой. n < 1 ->
//      ArgumentOutOfRangeException.
//
// Подумай, прежде чем писать:
//   • Важен ли порядок веток в switch-выражении? (Да. Почему?)
//   • Что будет, если ни одна ветка не подошла и нет "_"?
//   • Чем "is not null" лучше "!= null"?
//
// Проверка:  dotnet test --filter "FullyQualifiedName~Task32_"
//
// Подсказка: для п. 2 и п. 3 удобны шаблоны-кортежи: (country, weightKg) switch { ... }
// ============================================================================

public static class Describer
{
    public static string Describe(object? value) => throw new NotImplementedException();

    public static decimal ShippingCost(double weightKg, string country) => throw new NotImplementedException();

    public static string FizzBuzz(int n) => throw new NotImplementedException();
}
