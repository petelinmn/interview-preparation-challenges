namespace Tasks.Task74_AmbientContext;

// ============================================================================
// Задача 74: «Окружающий» контекст (AsyncLocal и ThreadLocal)
// ============================================================================
//
// Ознакомительная задача: данные, привязанные не к объекту, а к «потоку
// выполнения». В async-коде поток меняется после каждого await, поэтому
// ThreadLocal там ломается, а AsyncLocal — нет.
//
// 1. RequestContext (статический класс):
//    • CurrentUser — строка или null; хранится в AsyncLocal<string?>;
//      значение «течёт» через await и в дочерние Task.Run;
//    • Begin(user) устанавливает CurrentUser и возвращает IDisposable;
//      Dispose возвращает ПРЕДЫДУЩЕЕ значение (вложенные Begin работают
//      как стек).
//    Begin — ОБЫЧНЫЙ метод, не async: почему, объясни в комментарии.
//
// 2. PerThreadCounter : IDisposable (на ThreadLocal<int>):
//    • Increment() увеличивает счётчик ТЕКУЩЕГО потока и возвращает его;
//    • у каждого потока свой счётчик, начинается с 0;
//    • AllValues — сумма по всем потокам (подсказка: trackAllValues: true).
//
// Подумай, прежде чем писать:
//   • Что значит «execution context» и как AsyncLocal копируется в дочерние
//     задачи? Изменения в ребёнке видны родителю?
//   • Почему после await на ThreadLocal нельзя рассчитывать?
//   • Почему установка AsyncLocal внутри async-метода не видна вызывающему?
//
// Проверка:  dotnet test --filter "FullyQualifiedName~Task74_"
// ============================================================================

public static class RequestContext
{
    public static string? CurrentUser => throw new NotImplementedException();

    public static IDisposable Begin(string user) => throw new NotImplementedException();
}

public sealed class PerThreadCounter : IDisposable
{
    public int Increment() => throw new NotImplementedException();

    public int AllValues => throw new NotImplementedException();

    public void Dispose() => throw new NotImplementedException();
}
