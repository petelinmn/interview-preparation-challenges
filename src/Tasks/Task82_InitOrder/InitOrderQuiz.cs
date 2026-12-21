namespace Tasks.Task82_InitOrder;

// ============================================================================
// Задача 82: Порядок инициализации (поля, конструкторы, статика)
// ============================================================================
//
// Ознакомительная задача-викторина. Типы ниже уже написаны и работают.
// Твоя задача: БЕЗ запуска кода предсказать результат и вписать его в
// методы Expected*. Тест выполняет настоящий код и сверяет с твоим ответом.
//
// Вопрос 1. new QuizDerived(): в каком порядке выполнятся «события»
//   (каждое пишет строку в трассировку)? Вернуть нужно список строк ровно
//   так, как они появятся: ExpectedConstructionTrace().
//
// Вопрос 2. Чему равны статические поля A, B и C у StaticOrderQuiz
//   (после первого обращения к классу)? ExpectedStaticValues().
//
// Подумай, прежде чем писать:
//   • Что выполняется раньше: инициализаторы полей или конструктор?
//   • Что выполняется раньше: инициализаторы полей наследника или
//     конструктор базового класса? А в Visual Basic или C++?
//   • Что увидит виртуальный метод, вызванный из конструктора базового
//     класса, в ещё не заполненном наследнике?
//   • В каком порядке инициализируются статические поля и можно ли в
//     инициализаторе опираться на поле, объявленное НИЖЕ?
//
// Проверка:  dotnet test --filter "FullyQualifiedName~Task82_"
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
    // Вопрос 1: строки трассировки по порядку.
    public static string[] ExpectedConstructionTrace() => throw new NotImplementedException();

    // Вопрос 2: значения A, B, C.
    public static (int A, int B, int C) ExpectedStaticValues() => throw new NotImplementedException();
}
