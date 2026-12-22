namespace Tasks.Task47_Grid.Solution;

// ============================================================================
// РЕШЕНИЕ задачи 47. Не подглядывай, пока не попробуешь сам :)
// ============================================================================
//
// T[,] — прямоугольный массив одним блоком памяти; T[][] — массив ссылок на
// массивы (строки могут быть разной длины, больше аллокаций, но обычно быстрее
// на практике благодаря оптимизациям JIT). Внутри мы храним одномерный массив:
// индекс ячейки (x, y) равен y * Width + x.
//
// Индексатор — это свойство с параметрами: "this[int x, int y] { get; set; }".
//
// "{ get; }" без set — свойство только для чтения: значение задаётся в
// конструкторе. Свойство, в отличие от поля, можно позже наполнить логикой
// (проверкой, ленивым вычислением) без смены API.
//
// "(uint)x < (uint)Width" проверяет оба условия, x >= 0 и x < Width, за одно
// сравнение: отрицательное число в uint становится огромным.
//
// Row возвращает копию (ToArray): иначе вызывающий получил бы доступ к
// внутреннему состоянию.
// ============================================================================

public sealed class Grid<T>
{
    private readonly T[] _cells;

    public Grid(int width, int height)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(width, 1);
        ArgumentOutOfRangeException.ThrowIfLessThan(height, 1);

        Width = width;
        Height = height;
        _cells = new T[width * height];
    }

    public int Width { get; }

    public int Height { get; }

    public T this[int x, int y]
    {
        get => _cells[IndexOf(x, y)];
        set => _cells[IndexOf(x, y)] = value;
    }

    public bool InBounds(int x, int y) => (uint)x < (uint)Width && (uint)y < (uint)Height;

    public void Fill(T value) => Array.Fill(_cells, value);

    public IReadOnlyList<T> Row(int y)
    {
        if ((uint)y >= (uint)Height) throw new ArgumentOutOfRangeException(nameof(y));
        return _cells.AsSpan(y * Width, Width).ToArray();
    }

    public Grid<T> Transposed()
    {
        var result = new Grid<T>(Height, Width);
        for (var y = 0; y < Height; y++)
        {
            for (var x = 0; x < Width; x++)
                result[y, x] = this[x, y];
        }

        return result;
    }

    private int IndexOf(int x, int y)
    {
        if ((uint)x >= (uint)Width) throw new ArgumentOutOfRangeException(nameof(x));
        if ((uint)y >= (uint)Height) throw new ArgumentOutOfRangeException(nameof(y));
        return y * Width + x;
    }
}
