// ============================================================================
// РЕШЕНИЕ задачи 36. Не подглядывай, пока не попробуешь сам :)
// ============================================================================
//
// Вопросы интервьюеру: нужно ли разъединение (тогда другой подход), размеры
// данных, веса, ориентированность, нужен ли онлайн-режим.
//
// Разбор.
//   - Лес деревьев в массиве parent: корень указывает на себя. find идёт вверх
//     к корню; union подвешивает один корень под другой.
//   - Две эвристики: (1) объединение по размеру — меньшее дерево подвешивается к
//     большему, высота остаётся O(log n); (2) сжатие путей — после find все
//     узлы пути указывают прямо на корень. Вместе — амортизированно O(α(n)) —
//     практически константа.
//   - Сжатие путей делаем в два прохода: первый ищет корень, второй
//     перепрописывает parent. Рекурсивная версия на цепочке в сотни тысяч
//     элементов переполнила бы стек. (Без union по размеру цепочка может
//     возникнуть только вручную — но защита дешёвая.)
//   - find(&mut self): сжатие меняет структуру, поэтому нужен &mut, хотя
//     логически запрос «читающий».
//   - Краскал: сортируем рёбра по (вес, u, v); берём ребро, если оно
//     соединяет разные компоненты (union вернул true). Для несвязного графа
//     получается остовный лес. Сложность O(E log E).
//   - components: группируем по find и сортируем — обход вершин в порядке
//     возрастания гарантирует сортировку внутри групп, а первые элементы — порядок
//     между ними.
//
// Что обычно спрашивают дальше:
//   - Алгоритм Прима, динамическая связность, DSU с откатом (rollback),
//     «взвешенный» DSU (разности потенциалов).
// ============================================================================

pub struct UnionFind {
    parent: Vec<usize>,
    size: Vec<usize>,
    count: usize,
}

impl UnionFind {
    pub fn new(n: usize) -> Self {
        UnionFind {
            parent: (0..n).collect(),
            size: vec![1; n],
            count: n,
        }
    }

    pub fn find(&mut self, x: usize) -> usize {
        let mut root = x;
        while self.parent[root] != root {
            root = self.parent[root];
        }
        let mut cur = x;
        while self.parent[cur] != root {
            let next = self.parent[cur];
            self.parent[cur] = root;
            cur = next;
        }
        root
    }

    pub fn union(&mut self, a: usize, b: usize) -> bool {
        let (mut ra, mut rb) = (self.find(a), self.find(b));
        if ra == rb {
            return false;
        }
        if self.size[ra] < self.size[rb] {
            std::mem::swap(&mut ra, &mut rb);
        }
        self.parent[rb] = ra;
        self.size[ra] += self.size[rb];
        self.count -= 1;
        true
    }

    pub fn connected(&mut self, a: usize, b: usize) -> bool {
        self.find(a) == self.find(b)
    }

    pub fn count(&self) -> usize {
        self.count
    }

    pub fn size_of(&mut self, x: usize) -> usize {
        let root = self.find(x);
        self.size[root]
    }
}

pub fn components(n: usize, edges: &[(usize, usize)]) -> Vec<Vec<usize>> {
    let mut uf = UnionFind::new(n);
    for &(a, b) in edges {
        uf.union(a, b);
    }
    let mut groups: Vec<Vec<usize>> = Vec::new();
    let mut index_of_root: Vec<Option<usize>> = vec![None; n];
    for v in 0..n {
        let root = uf.find(v);
        match index_of_root[root] {
            Some(i) => groups[i].push(v),
            None => {
                index_of_root[root] = Some(groups.len());
                groups.push(vec![v]);
            }
        }
    }
    groups
}

pub fn kruskal(n: usize, edges: &[(usize, usize, u64)]) -> (u64, Vec<(usize, usize, u64)>) {
    let mut sorted: Vec<(usize, usize, u64)> = edges.to_vec();
    sorted.sort_by_key(|&(u, v, w)| (w, u, v));
    let mut uf = UnionFind::new(n);
    let mut total = 0u64;
    let mut chosen = Vec::new();
    for (u, v, w) in sorted {
        if uf.union(u, v) {
            total += w;
            chosen.push((u, v, w));
        }
    }
    (total, chosen)
}
