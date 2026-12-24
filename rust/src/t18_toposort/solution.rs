use std::cmp::Reverse;
use std::collections::{BinaryHeap, HashMap};

// ============================================================================
// РЕШЕНИЕ задачи 18. Не подглядывай, пока не попробуешь сам :)
// ============================================================================
//
// Вопросы интервьюеру: любой порядок или конкретный, что возвращать при цикле,
// размеры графа, нужны ли слои для параллельного запуска.
//
// Разбор.
//   - Алгоритм Кана: считаем для каждой вершины число НЕвыполненных
//     зависимостей (степень входа). Вершины с нулём готовы. Берём готовую,
//     «выполняем», у всех, кто от неё зависит, уменьшаем счётчик; кто дошёл до
//     нуля — становится готовым. Если выполнены не все — остался цикл.
//   - Детерминизм: готовые лежат в BinaryHeap<Reverse<..>> (min-heap) —
//     всегда выбираем наименьшее имя. HashMap для порядка использовать нельзя:
//     его обход случаен.
//   - Дубликаты зависимостей надо убрать ДО подсчёта степеней, иначе счётчик
//     уменьшится только один раз за ребро и вершина «застрянет».
//   - Приоритет ошибок: сначала Duplicate, потом UnknownDependency, затем
//     Cycle — так сообщение определяется входом, а не порядком обхода.
//   - Cycle возвращает ВСЕ незапланированные вершины: это и сам цикл, и то,
//     что от него зависит — пользователю полезнее знать полный список
//     заблокированного.
//   - Нет рекурсии: DFS на 50 000 вершин-цепочке переполнил бы стек потока,
//     а Кан использует кучу и векторы.
//   - levels: тот же Кан, но «волнами»: берём все готовые сразу, формируем
//     слой, затем следующую волну. Слои = критический путь + параллелизм.
//
// Что обычно спрашивают дальше:
//   - Поиск самого цикла (DFS с цветами), сильно связные компоненты (Тарьян),
//     критический путь с весами, инкрементальная пересборка.
// ============================================================================

#[derive(Debug, PartialEq, Eq)]
pub enum TopoError {
    Duplicate(String),
    UnknownDependency { task: String, dep: String },
    Cycle(Vec<String>),
}

struct Graph<'a> {
    names: Vec<&'a str>,
    dependents: Vec<Vec<usize>>,
    pending: Vec<usize>,
}

fn build<'a>(tasks: &'a [(&'a str, Vec<&'a str>)]) -> Result<Graph<'a>, TopoError> {
    let mut index: HashMap<&str, usize> = HashMap::new();
    for (i, (name, _)) in tasks.iter().enumerate() {
        if index.insert(name, i).is_some() {
            return Err(TopoError::Duplicate(name.to_string()));
        }
    }
    let mut dependents = vec![Vec::new(); tasks.len()];
    let mut pending = vec![0usize; tasks.len()];
    for (i, (name, deps)) in tasks.iter().enumerate() {
        let mut ids = Vec::with_capacity(deps.len());
        for dep in deps {
            match index.get(dep) {
                Some(&d) => ids.push(d),
                None => {
                    return Err(TopoError::UnknownDependency {
                        task: name.to_string(),
                        dep: dep.to_string(),
                    });
                }
            }
        }
        ids.sort_unstable();
        ids.dedup();
        pending[i] = ids.len();
        for d in ids {
            dependents[d].push(i);
        }
    }
    Ok(Graph {
        names: tasks.iter().map(|(n, _)| *n).collect(),
        dependents,
        pending,
    })
}

fn cycle_error(graph: &Graph, done: &[bool]) -> TopoError {
    let mut rest: Vec<String> = graph
        .names
        .iter()
        .zip(done)
        .filter(|(_, d)| !**d)
        .map(|(n, _)| n.to_string())
        .collect();
    rest.sort();
    TopoError::Cycle(rest)
}

pub fn topo_sort(tasks: &[(&str, Vec<&str>)]) -> Result<Vec<String>, TopoError> {
    let mut graph = build(tasks)?;
    let mut ready: BinaryHeap<Reverse<(&str, usize)>> = BinaryHeap::new();
    for i in 0..graph.names.len() {
        if graph.pending[i] == 0 {
            ready.push(Reverse((graph.names[i], i)));
        }
    }
    let mut done = vec![false; graph.names.len()];
    let mut order = Vec::with_capacity(graph.names.len());
    while let Some(Reverse((name, i))) = ready.pop() {
        done[i] = true;
        order.push(name.to_string());
        for &next in &graph.dependents[i] {
            graph.pending[next] -= 1;
            if graph.pending[next] == 0 {
                ready.push(Reverse((graph.names[next], next)));
            }
        }
    }
    if order.len() != graph.names.len() {
        return Err(cycle_error(&graph, &done));
    }
    Ok(order)
}

pub fn levels(tasks: &[(&str, Vec<&str>)]) -> Result<Vec<Vec<String>>, TopoError> {
    let mut graph = build(tasks)?;
    let mut wave: Vec<usize> = (0..graph.names.len())
        .filter(|&i| graph.pending[i] == 0)
        .collect();
    let mut done = vec![false; graph.names.len()];
    let mut result = Vec::new();
    while !wave.is_empty() {
        wave.sort_by_key(|&i| graph.names[i]);
        let mut next_wave = Vec::new();
        for &i in &wave {
            done[i] = true;
            for &next in &graph.dependents[i] {
                graph.pending[next] -= 1;
                if graph.pending[next] == 0 {
                    next_wave.push(next);
                }
            }
        }
        result.push(wave.iter().map(|&i| graph.names[i].to_string()).collect());
        wave = next_wave;
    }
    if done.iter().any(|d| !d) {
        return Err(cycle_error(&graph, &done));
    }
    Ok(result)
}
