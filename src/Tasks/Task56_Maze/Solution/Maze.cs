namespace Tasks.Task56_Maze.Solution;

// ============================================================================
// РЕШЕНИЕ задачи 56. Не подглядывай, пока не попробуешь сам :)
// ============================================================================
//
// BFS обходит клетки "волнами": сначала все на расстоянии 1 от старта, затем
// на расстоянии 2 и так далее. Поэтому первая найденная дорога до E —
// кратчайшая. DFS идёт вглубь и находит какой-то путь, не обязательно короткий.
//
// Структура — очередь (FIFO): клетки обрабатываются в порядке обнаружения.
// Чтобы не ходить по кругу, расстояние храним в массиве dist (-1 = ещё не
// были). Клетка получает расстояние в момент помещения в очередь, поэтому
// каждая клетка попадает в очередь максимум один раз: O(строки * столбцы).
//
// Четыре направления — массив смещений, а не четыре скопированных блока.
//
// Для рёбер с разными весами нужен Дейкстра (очередь с приоритетом, задача 55).
// ============================================================================

public static class Maze
{
    private static readonly (int Row, int Col)[] Directions = [(-1, 0), (1, 0), (0, -1), (0, 1)];

    public static int ShortestPath(IReadOnlyList<string> grid)
    {
        ArgumentNullException.ThrowIfNull(grid);

        var rows = grid.Count;
        var cols = rows == 0 ? 0 : grid[0].Length;
        (int Row, int Col)? start = null;
        (int Row, int Col)? exit = null;

        for (var r = 0; r < rows; r++)
        {
            if (grid[r].Length != cols) throw new ArgumentException("Rows must have equal length.", nameof(grid));

            for (var c = 0; c < cols; c++)
            {
                switch (grid[r][c])
                {
                    case 'S':
                        if (start is not null) throw new ArgumentException("Exactly one 'S' expected.", nameof(grid));
                        start = (r, c);
                        break;
                    case 'E':
                        if (exit is not null) throw new ArgumentException("Exactly one 'E' expected.", nameof(grid));
                        exit = (r, c);
                        break;
                    case '#' or '.':
                        break;
                    default:
                        throw new ArgumentException($"Unexpected character '{grid[r][c]}'.", nameof(grid));
                }
            }
        }

        if (start is null || exit is null)
            throw new ArgumentException("Both 'S' and 'E' are required.", nameof(grid));

        var distance = new int[rows, cols];
        for (var r = 0; r < rows; r++)
            for (var c = 0; c < cols; c++)
                distance[r, c] = -1;

        var queue = new Queue<(int Row, int Col)>();
        distance[start.Value.Row, start.Value.Col] = 0;
        queue.Enqueue(start.Value);

        while (queue.TryDequeue(out var cell))
        {
            if (cell == exit.Value) return distance[cell.Row, cell.Col];

            foreach (var (dr, dc) in Directions)
            {
                var r = cell.Row + dr;
                var c = cell.Col + dc;
                if (r < 0 || r >= rows || c < 0 || c >= cols) continue;
                if (grid[r][c] == '#' || distance[r, c] != -1) continue;

                distance[r, c] = distance[cell.Row, cell.Col] + 1;
                queue.Enqueue((r, c));
            }
        }

        return -1;
    }
}
