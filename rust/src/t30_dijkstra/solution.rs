use std::cmp::Reverse;
use std::collections::BinaryHeap;

// ============================================================================
// РЕШЕНИЕ задачи 30. Не подглядывай, пока не попробуешь сам :)
// ============================================================================
//
// Вопросы интервьюеру: отрицательные веса (Беллман-Форд), размер графа,
// нужен ли один путь или все, плотность (матрица смежности), эвристика для A*.
//
// Разбор.
//   - Дейкстра: жадно берём ближайший ещё не окончательный узел, «ослабляем»
//     его рёбра. Корректно только при неотрицательных весах — поэтому вес u64.
//   - BinaryHeap в Rust — max-куча. Reverse((dist, node)) превращает её в
//     min-кучу по расстоянию (кортеж сравнивается поэлементно).
//   - Вместо decrease-key (которого нет в BinaryHeap) кладём в кучу НОВУЮ запись
//     при каждом улучшении, а при извлечении устаревшую (d > dist[node])
//     пропускаем. Куча может содержать до E записей — отсюда O(E log E) = O(E log V).
//   - Восстановление пути: prev[v] = откуда пришли; идём от dst к src и
//     разворачиваем вектор. Если dst не достигнут, пути нет.
//   - Нулевые рёбра безопасны: условие улучшения строгое (<), цикл из нулевых
//     рёбер не зацикливается.
//   - saturating_add защищает от переполнения при огромных весах.
//   - Итеративно, без рекурсии: граф в сотни тысяч узлов не переполнит стек.
//
// Что обычно спрашивают дальше:
//   - A* (эвристика), двунаправленный поиск, Беллман-Форд и отрицательные
//     циклы, алгоритм Флойда-Уоршелла, 0-1 BFS.
// ============================================================================

#[derive(Debug, Clone, PartialEq, Eq)]
pub enum GraphError {
    OutOfRange(usize),
}

pub struct Graph {
    adj: Vec<Vec<(usize, u64)>>,
}

impl Graph {
    pub fn new(n: usize) -> Self {
        Graph {
            adj: vec![Vec::new(); n],
        }
    }

    fn check(&self, node: usize) -> Result<(), GraphError> {
        if node >= self.adj.len() {
            Err(GraphError::OutOfRange(node))
        } else {
            Ok(())
        }
    }

    pub fn add_edge(&mut self, u: usize, v: usize, w: u64) -> Result<(), GraphError> {
        self.check(u)?;
        self.check(v)?;
        self.adj[u].push((v, w));
        Ok(())
    }

    pub fn add_undirected(&mut self, u: usize, v: usize, w: u64) -> Result<(), GraphError> {
        self.check(u)?;
        self.check(v)?;
        self.adj[u].push((v, w));
        self.adj[v].push((u, w));
        Ok(())
    }

    fn run(&self, src: usize) -> Result<(Vec<Option<u64>>, Vec<Option<usize>>), GraphError> {
        self.check(src)?;
        let n = self.adj.len();
        let mut dist: Vec<Option<u64>> = vec![None; n];
        let mut prev: Vec<Option<usize>> = vec![None; n];
        let mut heap = BinaryHeap::new();
        dist[src] = Some(0);
        heap.push(Reverse((0u64, src)));
        while let Some(Reverse((d, u))) = heap.pop() {
            if dist[u].is_some_and(|best| d > best) {
                continue;
            }
            for &(v, w) in &self.adj[u] {
                let candidate = d.saturating_add(w);
                if dist[v].is_none_or(|best| candidate < best) {
                    dist[v] = Some(candidate);
                    prev[v] = Some(u);
                    heap.push(Reverse((candidate, v)));
                }
            }
        }
        Ok((dist, prev))
    }

    pub fn shortest_distances(&self, src: usize) -> Result<Vec<Option<u64>>, GraphError> {
        Ok(self.run(src)?.0)
    }

    pub fn shortest_path(
        &self,
        src: usize,
        dst: usize,
    ) -> Result<Option<(u64, Vec<usize>)>, GraphError> {
        self.check(dst)?;
        let (dist, prev) = self.run(src)?;
        let Some(total) = dist[dst] else {
            return Ok(None);
        };
        let mut path = vec![dst];
        let mut current = dst;
        while current != src {
            current = prev[current].expect("reachable node has a predecessor");
            path.push(current);
        }
        path.reverse();
        Ok(Some((total, path)))
    }

    pub fn reachable_count(&self, src: usize) -> Result<usize, GraphError> {
        Ok(self.run(src)?.0.iter().filter(|d| d.is_some()).count())
    }
}
