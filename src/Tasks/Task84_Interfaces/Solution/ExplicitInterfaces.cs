using System.Globalization;

namespace Tasks.Task84_Interfaces.Solution;

// ============================================================================
// РЕШЕНИЕ задачи 84. Не подглядывай, пока не попробуешь сам :)
// ============================================================================
//
// Явная реализация интерфейса: `string IFlyer.Move() => ...`. Без модификатора
// доступа; метод доступен ТОЛЬКО через переменную типа интерфейса. Зачем:
//   • два интерфейса требуют метод с одинаковой сигнатурой, но разный
//     смысл (как здесь: «лететь» и «плыть»);
//   • нужно спрятать часть интерфейса от публичного API класса (например,
//     ICollection.IsSynchronized у List<T> явно реализовано, чтобы не
//     засорять IntelliSense).
// Чтобы вызвать явную реализацию внутри класса, нужно привести this к
// интерфейсу: ((IFlyer)this).Move().
//
// Методы по умолчанию (C# 8): интерфейс может содержать готовую реализацию.
// Главные причины появления: добавлять новые члены в опубликованный интерфейс,
// не ломая всех его существующих реализаций, и делать «трейты». Нюансы:
//   • метод по умолчанию НЕ становится членом класса: Square.Describe()
//     не скомпилируется, нужно `IShape shape = square; shape.Describe()`;
//   • класс может переопределить его, реализовав метод (явно или неявно);
//   • из переопределения нельзя вызвать реализацию интерфейса по умолчанию
//     (синтаксиса `base(IShape).Describe()` в итоге не появилось);
//   • в отличие от абстрактного класса, в интерфейсе нет состояния
//     (полей экземпляра) и конструкторов, зато класс может реализовать
//     много интерфейсов.
//
// Числа форматируем с CultureInfo.InvariantCulture, иначе в русской
// локали получили бы "7,07" вместо "7.07".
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
        $"Shape with area {Area.ToString("0.##", CultureInfo.InvariantCulture)}";
}

public sealed class Duck : IFlyer, ISwimmer
{
    string IFlyer.Move() => "fly";

    string ISwimmer.Move() => "swim";

    public string Both() => $"{((IFlyer)this).Move()}+{((ISwimmer)this).Move()}";
}

public sealed class Square(double side) : IShape
{
    public double Area => side * side;
}

public sealed class Circle(double radius) : IShape
{
    public double Area => Math.PI * radius * radius;

    string IShape.Describe() => $"Circle r={radius.ToString("0.##", CultureInfo.InvariantCulture)}";
}
