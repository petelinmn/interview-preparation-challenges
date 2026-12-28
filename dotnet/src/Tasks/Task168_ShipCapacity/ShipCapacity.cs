namespace Tasks.Task168_ShipCapacity;

// ============================================================================
// Задача 168: бинарный поиск по ответу
// ============================================================================
//
// Посылки нужно отправить за days дней строго в порядке массива. Найди
// минимальную грузоподъёмность судна.
// Веса положительные; days >= 1, иначе ArgumentOutOfRangeException;
// пустой массив -> 0. Сумма весов может не влезать в int.
//
// Проверка:  dotnet test --filter "FullyQualifiedName~Task168_"
// ============================================================================

public static class ShipCapacity
{
    public static long Minimal(int[] weights, int days) => throw new NotImplementedException();
}
