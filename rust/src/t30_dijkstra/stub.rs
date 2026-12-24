// ============================================================================
// Задача 30: кратчайшие пути (Дейкстра) на BinaryHeap
// ============================================================================
//
// Контекст. Карта дорог с весами рёбер (минуты, километры). Нужны расстояния
// от точки до всех остальных и сам маршрут.
//
// Требования (Graph на узлах 0..n):
//   1. Graph::new(n); add_edge(u, v, w) -> Result<(), GraphError> — ориентированное
//      ребро с неотрицательным весом (u64); add_undirected(u, v, w) — оба
//      направления. GraphError::OutOfRange(node), если u или v >= n.
//   2. shortest_distances(&self, src) -> Result<Vec<Option<u64>>, GraphError>:
//      расстояние до каждого узла (None — недостижим; до самого себя — Some(0)).
//   3. shortest_path(&self, src, dst) -> Result<Option<(u64, Vec<usize>)>, GraphError>:
//      длина и список узлов от src до dst включительно; None, если пути нет.
//      src == dst -> Some((0, vec![src])).
//   4. Рёбра с нулевым весом допустимы. Параллельные рёбра и петли допустимы.
//   5. Сложность O((V + E) log V): используй BinaryHeap<Reverse<(u64, usize)>>
//      и пропускай устаревшие записи кучи. Никакой рекурсии. Сумма весов не
//      должна переполнять u64 молча: используй saturating_add (путь длиннее
//      u64::MAX считается недостижимым не требуется — просто не паникуй).
//   6. reachable_count(&self, src) -> Result<usize, GraphError> — число
//      достижимых узлов, включая сам src.
//
// Подумай, прежде чем писать:
//   - Какие вопросы задать интервьюеру? (Отрицательные веса — тогда Беллман-Форд.
//     Размер графа? Нужен один путь или все? Плотный граф — матрица?)
//   - Почему BinaryHeap — max-heap и как это обходят (Reverse)?
//   - Зачем «устаревшие записи» и как их отбрасывать (сравнить dist с
//     лучшим известным)?
//   - Когда A* лучше Дейкстры?
//
// Проверка:  cargo test t30_dijkstra
//            cargo test --features solution t30_dijkstra   (против решения)
//
// Подсказки, если застрянешь (читай по одной):
//   1. dist: Vec<Option<u64>> или Vec<u64> со значением MAX как «бесконечность».
//   2. prev: Vec<Option<usize>> для восстановления пути.
// ============================================================================

#[derive(Debug, Clone, PartialEq, Eq)]
pub enum GraphError {
    OutOfRange(usize),
}

pub struct Graph {
    // TODO: поля
}

impl Graph {
    pub fn new(_n: usize) -> Self {
        todo!()
    }

    pub fn add_edge(&mut self, _u: usize, _v: usize, _w: u64) -> Result<(), GraphError> {
        todo!()
    }

    pub fn add_undirected(&mut self, _u: usize, _v: usize, _w: u64) -> Result<(), GraphError> {
        todo!()
    }

    pub fn shortest_distances(&self, _src: usize) -> Result<Vec<Option<u64>>, GraphError> {
        todo!()
    }

    pub fn shortest_path(
        &self,
        _src: usize,
        _dst: usize,
    ) -> Result<Option<(u64, Vec<usize>)>, GraphError> {
        todo!()
    }

    pub fn reachable_count(&self, _src: usize) -> Result<usize, GraphError> {
        todo!()
    }
}
