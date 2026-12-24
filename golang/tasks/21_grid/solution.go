//go:build solution

package grid

// ============================================================================
// РЕШЕНИЕ задачи 21. Не подглядывай, пока не попробуешь сам :)
// ============================================================================
//
// Вопросы интервьюеру: диагонали, веса (Дейкстра/A*), размер сетки.
//
// Разбор.
//   - Острова и заливка — обход графа, где вершины — клетки, рёбра — соседство.
//     DFS (стек) и BFS (очередь) одинаково годятся; главное — помечать клетку
//     посещённой при ПОСТАНОВКЕ в стек, а не при извлечении, иначе одна клетка
//     попадёт в стек многократно.
//   - Рекурсивный DFS на сетке миллион клеток перегрузит стек вызовов (в Go
//     стек растёт динамически, но до лимита 1 ГБ по умолчанию; всё равно
//     безопаснее явный стек).
//   - Кратчайший путь по невзвешенному графу — BFS: волна расходится по
//     слоям, поэтому первая достигнутая E — на минимальном расстоянии.
//   - Очередь — срез и индекс головы: append в хвост, head++ вместо
//     queue = queue[1:] (хотя и это в Go допустимо, но удерживает память).
//   - Порядок соседей фиксируем таблицей направлений: предсказуемо и удобно
//     тестировать.
//
// Что обычно спрашивают дальше:
//   - Дейкстра/A* для клеток с весами, восстановление пути (карта родителей).
//   - Union-Find для динамических островов.
// ============================================================================

var dirs = [4][2]int{{-1, 0}, {0, 1}, {1, 0}, {0, -1}}

func Neighbors(g []string, row, col int) [][2]int {
	var result [][2]int
	for _, d := range dirs {
		r, c := row+d[0], col+d[1]
		if r >= 0 && r < len(g) && c >= 0 && c < len(g[r]) {
			result = append(result, [2]int{r, c})
		}
	}
	return result
}

func CountIslands(g []string) int {
	visited := make([][]bool, len(g))
	for i := range g {
		visited[i] = make([]bool, len(g[i]))
	}
	count := 0
	for r := range g {
		for c := range g[r] {
			if g[r][c] != '1' || visited[r][c] {
				continue
			}
			count++
			stack := [][2]int{{r, c}}
			visited[r][c] = true
			for len(stack) > 0 {
				cur := stack[len(stack)-1]
				stack = stack[:len(stack)-1]
				for _, n := range Neighbors(g, cur[0], cur[1]) {
					if g[n[0]][n[1]] == '1' && !visited[n[0]][n[1]] {
						visited[n[0]][n[1]] = true
						stack = append(stack, n)
					}
				}
			}
		}
	}
	return count
}

func FloodFill(g [][]byte, row, col int, fill byte) {
	if row < 0 || row >= len(g) || col < 0 || col >= len(g[row]) {
		return
	}
	original := g[row][col]
	if original == fill {
		return
	}
	stack := [][2]int{{row, col}}
	g[row][col] = fill
	for len(stack) > 0 {
		cur := stack[len(stack)-1]
		stack = stack[:len(stack)-1]
		for _, d := range dirs {
			r, c := cur[0]+d[0], cur[1]+d[1]
			if r >= 0 && r < len(g) && c >= 0 && c < len(g[r]) && g[r][c] == original {
				g[r][c] = fill
				stack = append(stack, [2]int{r, c})
			}
		}
	}
}

func ShortestPath(g []string) (int, bool) {
	var start, end [2]int
	foundS, foundE := false, false
	for r := range g {
		for c := range g[r] {
			switch g[r][c] {
			case 'S':
				start, foundS = [2]int{r, c}, true
			case 'E':
				end, foundE = [2]int{r, c}, true
			}
		}
	}
	if !foundS || !foundE {
		return 0, false
	}
	dist := map[[2]int]int{start: 0}
	queue := [][2]int{start}
	for head := 0; head < len(queue); head++ {
		cur := queue[head]
		if cur == end {
			return dist[cur], true
		}
		for _, n := range Neighbors(g, cur[0], cur[1]) {
			if g[n[0]][n[1]] == '#' {
				continue
			}
			if _, seen := dist[n]; !seen {
				dist[n] = dist[cur] + 1
				queue = append(queue, n)
			}
		}
	}
	return 0, false
}
