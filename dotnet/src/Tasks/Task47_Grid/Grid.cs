namespace Tasks.Task47_Grid;

// ============================================================================
// Задача 47: индексатор, свойства, обобщённый класс
// ============================================================================
//
// Ознакомительная задача: индексатор this[x, y], свойства только для чтения,
// проверка границ, обобщённый класс.
//
// Требования к Grid<T> (двумерная сетка шириной Width и высотой Height):
//   1. new Grid<T>(width, height): width или height < 1 ->
//      ArgumentOutOfRangeException. Ячейки сначала содержат default(T).
//   2. Индексатор grid[x, y] на чтение и запись; x — столбец (0..Width-1),
//      y — строка (0..Height-1). Вне границ -> ArgumentOutOfRangeException.
//   3. InBounds(x, y) — попадает ли точка в сетку.
//   4. Fill(value) — заполнить все ячейки.
//   5. Row(y) — копия строки y (Width элементов, слева направо). Изменение
//      возвращённого списка сетку не меняет. y вне границ -> ArgumentOutOfRangeException.
//   6. Transposed() — НОВАЯ сетка Height x Width, где t[y, x] == this[x, y].
//      Исходная сетка не меняется.
//
// Подумай, прежде чем писать:
//   • Чем T[,] отличается от T[][]? Что лучше хранить внутри?
//   • Как из двух координат получить индекс в одномерном массиве?
//   • Чем свойство отличается от поля? Зачем "{ get; }" без set?
//   • Быстрая проверка границ: чем помогает "(uint)x < (uint)Width"?
//
// Проверка:  dotnet test --filter "FullyQualifiedName~Task47_"
// ============================================================================

public sealed class Grid<T>
{
    public Grid(int width, int height) => throw new NotImplementedException();

    public int Width => throw new NotImplementedException();

    public int Height => throw new NotImplementedException();

    public T this[int x, int y]
    {
        get => throw new NotImplementedException();
        set => throw new NotImplementedException();
    }

    public bool InBounds(int x, int y) => throw new NotImplementedException();

    public void Fill(T value) => throw new NotImplementedException();

    public IReadOnlyList<T> Row(int y) => throw new NotImplementedException();

    public Grid<T> Transposed() => throw new NotImplementedException();
}
