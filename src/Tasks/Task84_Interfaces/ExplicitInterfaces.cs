namespace Tasks.Task84_Interfaces;

// ============================================================================
// Задача 84: Интерфейсы: явная реализация и методы по умолчанию
// ============================================================================
//
// Ознакомительная задача: два редко используемых, но часто спрашиваемых
// механизма интерфейсов. Интерфейсы уже объявлены, реализуй классы.
//
// 1. Duck реализует IFlyer и ISwimmer, и в ОБОИХ есть метод string Move().
//    Явная реализация: ((IFlyer)duck).Move() == "fly",
//    ((ISwimmer)duck).Move() == "swim". Публичного метода Move у класса Duck
//    быть НЕ должно. Публичный метод Both() возвращает "fly+swim".
//
// 2. IShape имеет метод по умолчанию Describe() (default interface member):
//    "Shape with area 9" (число в формате "0.##", инвариантная культура).
//    • Square(side) — Area = side * side; Describe НЕ реализует и
//      использует реализацию по умолчанию.
//    • Circle(radius) — Area = π r²; свой Describe() == "Circle r=1.5"
//      (радиус в инвариантной культуре).
//
// Подумай, прежде чем писать:
//   • Для чего нужна явная реализация интерфейса (два метода с одной
//     сигнатурой; скрыть метод от публичного API класса)?
//   • Почему метод по умолчанию виден только через переменную типа
//     интерфейса, а не через переменную типа Square?
//   • Для чего default interface members были добавлены в язык?
//   • Чем интерфейс с методами по умолчанию отличается от абстрактного класса?
//
// Проверка:  dotnet test --filter "FullyQualifiedName~Task84_"
// ============================================================================

public interface IFlyer
{
    string Move();
}

public interface ISwimmer
{
    string Move();
}

public interface IShape
{
    double Area { get; }

    string Describe() =>
        $"Shape with area {Area.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture)}";
}

public sealed class Duck : IFlyer, ISwimmer
{
    public string Both() => throw new NotImplementedException();

    // Реализуй Move() для IFlyer и для ISwimmer явно (здесь они пока
    // заглушки, чтобы заготовка компилировалась; замени их на явные
    // реализации `string IFlyer.Move() => ...`).
    public string Move() => throw new NotImplementedException();
}

public sealed class Square : IShape
{
    public Square(double side) => throw new NotImplementedException();

    public double Area => throw new NotImplementedException();
}

public sealed class Circle : IShape
{
    public Circle(double radius) => throw new NotImplementedException();

    public double Area => throw new NotImplementedException();

    // Реализуй собственный Describe() для IShape.
}
