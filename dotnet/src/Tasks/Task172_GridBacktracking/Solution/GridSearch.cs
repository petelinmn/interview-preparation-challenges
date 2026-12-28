namespace Tasks.Task172_GridBacktracking.Solution;

// Ферзи: по одному на строку; занятые столбцы и диагонали в множествах, проверка
// за O(1). Диагонали: row+col и row-col постоянны.
// Поиск слова: DFS из каждой клетки с пометкой «посещена» и её снятием на
// обратном пути. Отдельный массив пометок не портит доску.

public static class GridSearch
{
    public static int QueensCount(int n)
    {
        var columns = new HashSet<int>();
        var sums = new HashSet<int>();
        var differences = new HashSet<int>();
        return Place(0);

        int Place(int row)
        {
            if (row == n) return 1;

            var count = 0;
            for (var col = 0; col < n; col++)
            {
                if (columns.Contains(col) || sums.Contains(row + col) || differences.Contains(row - col))
                    continue;

                columns.Add(col);
                sums.Add(row + col);
                differences.Add(row - col);
                count += Place(row + 1);
                columns.Remove(col);
                sums.Remove(row + col);
                differences.Remove(row - col);
            }

            return count;
        }
    }

    public static bool Contains(char[][] board, string word)
    {
        if (word.Length == 0) return true;

        var visited = new HashSet<(int, int)>();
        for (var row = 0; row < board.Length; row++)
            for (var col = 0; col < board[row].Length; col++)
                if (Match(row, col, 0))
                    return true;

        return false;

        bool Match(int row, int col, int index)
        {
            if (row < 0 || row >= board.Length || col < 0 || col >= board[row].Length
                || board[row][col] != word[index] || !visited.Add((row, col)))
                return false;

            var found = index == word.Length - 1
                || Match(row + 1, col, index + 1) || Match(row - 1, col, index + 1)
                || Match(row, col + 1, index + 1) || Match(row, col - 1, index + 1);

            visited.Remove((row, col));
            return found;
        }
    }
}
