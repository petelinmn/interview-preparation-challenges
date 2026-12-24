"""
РЕШЕНИЕ задачи 15. Не подглядывай, пока не попробуешь сам :)

Вопросы интервьюеру: размер графа, нужна ли устойчивость порядка, уникален ли
порядок (нет — зависимости образуют частичный порядок).

Разбор.
  - Алгоритм Кана: считаем для каждой задачи число неисполненных зависимостей,
    задачи с нулём кладём в heap (даёт лексикографический порядок), при
    «исполнении» уменьшаем счётчики зависящих. Если вышло меньше вершин, чем
    есть, остался цикл.
  - Чтобы показать цикл, делаем DFS с тремя цветами: встретив серую вершину,
    вырезаем путь от неё из стека. Это точнее, чем просто «цикл есть».
  - Зависимости вне ключей добавляем как вершины без зависимостей.
  - Уровни параллелизма — это длина самого длинного пути до вершины; считаем
    в порядке топологической сортировки.
  - В стандартной библиотеке есть graphlib.TopologicalSorter (он тоже
    бросает CycleError) — на интервью обычно просят написать самому.

Что спрашивают дальше: критический путь, инкрементальная пересборка, граф на
миллион вершин (итеративный DFS вместо рекурсии).
"""
import heapq


class CycleError(ValueError):
    def __init__(self, cycle):
        super().__init__("cycle: " + " -> ".join(map(str, cycle)))
        self.cycle = cycle


def _graph(deps):
    graph = {}
    for task, requires in deps.items():
        graph.setdefault(task, set()).update(requires)
        for dep in requires:
            graph.setdefault(dep, set())
    return graph


def _find_cycle(graph):
    state = {}
    path = []

    def visit(node):
        state[node] = 1
        path.append(node)
        for dep in sorted(graph[node]):
            if state.get(dep) == 1:
                return path[path.index(dep):] + [dep]
            if dep not in state:
                found = visit(dep)
                if found:
                    return found
        path.pop()
        state[node] = 2
        return None

    for node in sorted(graph):
        if node not in state:
            found = visit(node)
            if found:
                return found
    return None


def resolve_order(deps):
    graph = _graph(deps)
    waiting = {task: len(requires) for task, requires in graph.items()}
    dependents = {task: [] for task in graph}
    for task, requires in graph.items():
        for dep in requires:
            dependents[dep].append(task)
    ready = [task for task, n in waiting.items() if n == 0]
    heapq.heapify(ready)
    order = []
    while ready:
        task = heapq.heappop(ready)
        order.append(task)
        for nxt in dependents[task]:
            waiting[nxt] -= 1
            if waiting[nxt] == 0:
                heapq.heappush(ready, nxt)
    if len(order) != len(graph):
        raise CycleError(_find_cycle(graph))
    return order


def parallel_levels(deps):
    graph = _graph(deps)
    level = {}
    for task in resolve_order(deps):
        level[task] = 1 + max((level[d] for d in graph[task]), default=-1)
    levels = []
    for task, n in level.items():
        while len(levels) <= n:
            levels.append([])
        levels[n].append(task)
    return [sorted(group) for group in levels]
