namespace Tasks.Task165_TreeCodec;

// ============================================================================
// Задача 165: сериализация дерева
// ============================================================================
//
// Serialize превращает дерево в строку, Deserialize восстанавливает то же самое
// дерево (record Node сравнивается по значению). Значения — любые int, повторы
// возможны. Пустое дерево — тоже дерево. Битая строка -> FormatException.
// Формат выбери сам.
//
// Проверка:  dotnet test --filter "FullyQualifiedName~Task165_"
// ============================================================================

public sealed record Node(int Value, Node? Left = null, Node? Right = null);

public static class TreeCodec
{
    public static string Serialize(Node? root) => throw new NotImplementedException();

    public static Node? Deserialize(string text) => throw new NotImplementedException();
}
