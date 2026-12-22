namespace Tasks.Task82_InitOrder.Solution;

// ============================================================================
// РЕШЕНИЕ задачи 82. Не подглядывай, пока не попробуешь сам :)
// ============================================================================
//
// Порядок при new QuizDerived() в C#:
//   1. инициализаторы полей НАСЛЕДНИКА (в порядке объявления);
//   2. вызов конструктора базового класса:
//        2а. инициализаторы полей базового класса;
//        2б. тело конструктора базового класса;
//   3. тело конструктора наследника.
//
// Обратите внимание на пункт 1: в C# поля наследника инициализируются
// ДО конструктора базового класса (в VB и многих других языках наоборот).
// Сделано это, чтобы виртуальный вызов из конструктора базы уже видел
// проинициализированные поля наследника, но ТОЛЬКО те, что заданы
// инициализатором. Присваивание в теле конструктора ещё не выполнено.
//
// Поэтому Hook(), вызванный из конструктора базы, попадает в переопределение
// наследника (виртуальный вызов всегда идёт по реальному типу объекта), но
// видит _name == null: `_name = "set"` находится в теле конструктора
// наследника, которое ещё не выполнялось. Вывод: НЕ вызывайте виртуальные
// методы из конструкторов. Анализатор CA2214 как раз об этом.
//
// Итоговая трассировка:
//   Derived field, Base field, Base ctor, Derived.Hook name=null, Derived ctor
//
// Статика. Инициализаторы статических полей выполняются в порядке
// объявления (сверху вниз), один раз при первом обращении к типу (или
// сразу при загрузке, если нет явного статического конструктора:
// beforefieldinit).
//   A = B + 1: на этот момент B ещё не инициализировано (0), A = 1;
//   B = 5;
//   C = A + B = 1 + 5 = 6.
// Именно потому, что поля static readonly, а не const. Для const компилятор
// подставил бы значение на этапе компиляции, и A оказалось бы равно 6.
// Циклические зависимости между статиками разных классов дают ещё более
// странные результаты: поэтому статику держат простой.
// ============================================================================

public static class InitTrace
{
    [ThreadStatic]
    private static List<string>? _sink;

    public static List<string> Capture(Action action)
    {
        var list = new List<string>();
        _sink = list;
        try
        {
            action();
        }
        finally
        {
            _sink = null;
        }

        return list;
    }

    public static int Log(string message)
    {
        _sink?.Add(message);
        return 0;
    }
}

public class QuizBase
{
    private readonly int _baseField = InitTrace.Log("Base field");

    public QuizBase()
    {
        InitTrace.Log("Base ctor");
        Hook();
    }

    protected virtual void Hook() => InitTrace.Log("Base.Hook");
}

public class QuizDerived : QuizBase
{
    private readonly int _derivedField = InitTrace.Log("Derived field");
    private string? _name;

    public QuizDerived()
    {
        _name = "set";
        InitTrace.Log("Derived ctor");
    }

    protected override void Hook() => InitTrace.Log($"Derived.Hook name={_name ?? "null"}");
}

public static class StaticOrderQuiz
{
    public static readonly int A = B + 1;
    public static readonly int B = 5;
    public static readonly int C = A + B;
}

public static class Quiz
{
    public static string[] ExpectedConstructionTrace() =>
    [
        "Derived field",
        "Base field",
        "Base ctor",
        "Derived.Hook name=null",
        "Derived ctor",
    ];

    public static (int A, int B, int C) ExpectedStaticValues() => (1, 5, 6);
}
