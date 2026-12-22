using Tasks.Task56_Maze;

namespace Tasks.Tests;

public class Task56_MazeTests
{
    [Fact]
    public void StraightLine() => Assert.Equal(3, Maze.ShortestPath(["S..E"]));

    [Fact]
    public void Adjacent() => Assert.Equal(1, Maze.ShortestPath(["SE"]));

    [Fact]
    public void GoesAroundWall()
    {
        string[] grid =
        [
            "S.#.",
            "..#E",
            "....",
        ];

        // вниз-вниз, вправо x3, вверх-вверх... Кратчайший: (0,0)->(1,0)->(2,0)->(2,1)->(2,2)->(2,3)->(1,3)
        Assert.Equal(6, Maze.ShortestPath(grid));
    }

    [Fact]
    public void ChoosesShorterOfTwoRoutes()
    {
        string[] grid =
        [
            "S.....",
            ".####.",
            ".#E...",
            ".#.###",
            "......",
        ];

        // Верхний обход: 5 вправо + 2 вниз + 3 влево = 10 шагов.
        // Нижний обход: 4 вниз + 2 вправо + 2 вверх = 8 шагов.
        Assert.Equal(8, Maze.ShortestPath(grid));
    }

    [Fact]
    public void NoPath_ReturnsMinusOne()
    {
        string[] grid =
        [
            "S#E",
            "##.",
        ];

        Assert.Equal(-1, Maze.ShortestPath(grid));
    }

    [Fact]
    public void DoesNotMoveDiagonally()
    {
        string[] grid =
        [
            "S#",
            "#E",
        ];

        Assert.Equal(-1, Maze.ShortestPath(grid));
    }

    [Fact]
    public void StartAndExitOrderDoesNotMatter() =>
        Assert.Equal(3, Maze.ShortestPath(["E..S"]));

    [Theory]
    [InlineData("S.", "E")]          // строки разной длины
    [InlineData("S.E", "x..")]       // неизвестный символ
    [InlineData("S.S", "..E")]       // два старта
    [InlineData("S.E", ".E.")]       // два выхода
    [InlineData("...", "..E")]       // нет старта
    [InlineData("S..", "...")]       // нет выхода
    public void InvalidGrid_Throws(string row1, string row2) =>
        Assert.Throws<ArgumentException>(() => Maze.ShortestPath([row1, row2]));

    [Fact]
    public void EmptyGrid_Throws() => Assert.Throws<ArgumentException>(() => Maze.ShortestPath([]));

    [Fact]
    public void Null_Throws() => Assert.Throws<ArgumentNullException>(() => Maze.ShortestPath(null!));

    [Fact(Timeout = 10_000)]
    public async Task LargeEmptyGrid_IsFast() => await Task.Run(() =>
    {
        const int size = 1000;
        var rows = Enumerable.Range(0, size).Select(_ => new string('.', size)).ToArray();
        rows[0] = "S" + rows[0][1..];
        rows[size - 1] = rows[size - 1][..^1] + "E";

        Assert.Equal(2 * (size - 1), Maze.ShortestPath(rows));
    });

    [Fact(Timeout = 10_000)]
    public async Task LargeSnake_IsFast() => await Task.Run(() =>
    {
        // Змейка: единственная дорога длиной ~ size * size / 2
        const int size = 301;
        var rows = new List<string>();
        for (var r = 0; r < size; r++)
        {
            if (r % 2 == 0)
            {
                rows.Add(new string('.', size));
            }
            else
            {
                var wall = new char[size];
                Array.Fill(wall, '#');
                wall[r % 4 == 1 ? size - 1 : 0] = '.';
                rows.Add(new string(wall));
            }
        }

        rows[0] = "S" + rows[0][1..];
        rows[^1] = rows[^1][..^1] + "E";

        var steps = Maze.ShortestPath(rows);

        Assert.True(steps > size * size / 3, $"path too short: {steps}");
    });
}
