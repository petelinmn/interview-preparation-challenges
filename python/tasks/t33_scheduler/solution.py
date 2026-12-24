"""
РЕШЕНИЕ задачи 33. Не подглядывай, пока не попробуешь сам :)

Вопросы интервьюеру: потоки и ожидание (threading.Condition с таймаутом),
сохранение на диск, точность и часовые пояса.

Разбор.
  - heapq — двоичная куча на списке: heappush/heappop за O(log n), минимум
    всегда первый. Кортеж (run_at, -priority, id) сортирует лексикографически:
    сначала время, потом приоритет (минус делает «больше — раньше»), потом id
    даёт стабильность и избавляет от сравнения непорівнюваемых данных.
  - Удалять из середины кучи дорого, поэтому ленивое удаление: запись остаётся
    в куче, а при извлечении проверяем, что задача ещё активна и версия
    записи актуальна. Цена — память под «мёртвые» записи; их можно подчищать,
    когда мёртвых больше половины.
  - reschedule = пометить старую запись устаревшей (версия) и положить новую.
  - Повторяющаяся задача планируется от запланированного времени (run_at +
    interval), а не от «сейчас»: так нет накопления дрейфа. Защита от лавины:
    лимит 100 срабатываний на один вызов due().
  - len считаем по словарю активных, а не по длине кучи.

Что спрашивают дальше: колесо таймеров (timing wheel), cron-выражения,
распределённые планировщики (блокировки, идемпотентность).
"""
import heapq


class Scheduler:
    _LIMIT = 100

    def __init__(self, clock):
        self._clock = clock
        self._heap = []
        self._tasks = {}
        self._next_id = 1

    def _push(self, task_id):
        task = self._tasks[task_id]
        heapq.heappush(self._heap, (task["run_at"], -task["priority"], task_id, task["version"]))

    def _add(self, name, run_at, priority, interval):
        task_id = self._next_id
        self._next_id += 1
        self._tasks[task_id] = {"name": name, "run_at": run_at, "priority": priority,
                                "interval": interval, "version": 0}
        self._push(task_id)
        return task_id

    def schedule(self, name, run_at, priority=0):
        return self._add(name, run_at, priority, None)

    def every(self, name, interval, first_run_at=None, priority=0):
        if interval <= 0:
            raise ValueError("interval must be > 0")
        start = self._clock() + interval if first_run_at is None else first_run_at
        return self._add(name, start, priority, interval)

    def _is_live(self, entry):
        _, _, task_id, version = entry
        task = self._tasks.get(task_id)
        return task is not None and task["version"] == version

    def _drop_dead(self):
        while self._heap and not self._is_live(self._heap[0]):
            heapq.heappop(self._heap)

    def due(self):
        now = self._clock()
        result = []
        repeats = {}
        while True:
            self._drop_dead()
            if not self._heap or self._heap[0][0] > now:
                return result
            run_at, _, task_id, _ = heapq.heappop(self._heap)
            task = self._tasks[task_id]
            result.append(task["name"])
            if task["interval"] is None:
                del self._tasks[task_id]
                continue
            repeats[task_id] = repeats.get(task_id, 0) + 1
            task["run_at"] = run_at + task["interval"]
            if repeats[task_id] >= self._LIMIT:
                task["run_at"] = max(task["run_at"], now + task["interval"])
            self._push(task_id)

    def next_run_at(self):
        self._drop_dead()
        return self._heap[0][0] if self._heap else None

    def cancel(self, task_id):
        return self._tasks.pop(task_id, None) is not None

    def reschedule(self, task_id, new_run_at):
        task = self._tasks.get(task_id)
        if task is None:
            return False
        task["version"] += 1
        task["run_at"] = new_run_at
        self._push(task_id)
        return True

    def __len__(self):
        return len(self._tasks)
