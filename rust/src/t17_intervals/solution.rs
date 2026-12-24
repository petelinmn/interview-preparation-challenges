// ============================================================================
// РЕШЕНИЕ задачи 17. Не подглядывай, пока не попробуешь сам :)
// ============================================================================
//
// Вопросы интервьюеру: границы (полуоткрытые/закрытые), пустые интервалы,
// размеры данных, нужна ли потоковая обработка.
//
// Разбор.
//   - Полуинтервалы [start, end): длина = end - start, склейка соседних
//     тривиальна (end == start следующего), нет «+1». Пустой интервал просто
//     отфильтровываем в начале.
//   - merge: сортировка по start, затем один проход: если start очередного
//     <= end последнего в результате — расширяем last.end = max(...), иначе
//     добавляем новый. Асимптотика O(n log n) из-за сортировки.
//   - insert в отсортированный список: три фазы за O(n) — всё, что целиком
//     левее new (end < new.start), копируем; всё пересекающееся/соседнее
//     (start <= new.end) сливаем в new; остаток копируем.
//   - total_covered = сумма длин merge(...): пересечения учитываются один раз.
//   - free_slots: обрезаем busy по day, сливаем, затем «дырки» между
//     занятыми и по краям дня.
//   - max_overlap: события (точка, delta) с delta=+1 на start и -1 на end.
//     Кортежи сортируются по (точка, delta), поэтому в одной точке -1 идёт
//     РАНЬШЕ +1 — именно это реализует «конец не включён». Затем бегущая
//     сумма и её максимум.
//   - Переполнение: i64, но разность end - start у экстремальных значений
//     могла бы переполниться; в учебной задаче значения умеренные.
//
// Что обычно спрашивают дальше:
//   - Дерево интервалов (интервальное дерево, augmented BST), «встречи» в
//     потоке, пересечение двух отсортированных списков интервалов.
// ============================================================================

#[derive(Debug, Clone, Copy, PartialEq, Eq)]
pub struct Interval {
    pub start: i64,
    pub end: i64,
}

impl Interval {
    pub fn new(start: i64, end: i64) -> Self {
        Interval { start, end }
    }

    fn is_empty(&self) -> bool {
        self.start >= self.end
    }
}

pub fn merge(intervals: Vec<Interval>) -> Vec<Interval> {
    let mut items: Vec<Interval> = intervals.into_iter().filter(|i| !i.is_empty()).collect();
    items.sort_by_key(|i| i.start);
    let mut result: Vec<Interval> = Vec::with_capacity(items.len());
    for item in items {
        match result.last_mut() {
            Some(last) if item.start <= last.end => last.end = last.end.max(item.end),
            _ => result.push(item),
        }
    }
    result
}

pub fn insert(sorted: &[Interval], new: Interval) -> Vec<Interval> {
    if new.is_empty() {
        return sorted.iter().copied().filter(|i| !i.is_empty()).collect();
    }
    let mut result = Vec::with_capacity(sorted.len() + 1);
    let mut merged = new;
    let mut placed = false;
    for &item in sorted.iter().filter(|i| !i.is_empty()) {
        if item.end < merged.start {
            result.push(item);
        } else if item.start > merged.end {
            if !placed {
                result.push(merged);
                placed = true;
            }
            result.push(item);
        } else {
            merged.start = merged.start.min(item.start);
            merged.end = merged.end.max(item.end);
        }
    }
    if !placed {
        result.push(merged);
    }
    result
}

pub fn total_covered(intervals: &[Interval]) -> i64 {
    merge(intervals.to_vec())
        .iter()
        .map(|i| i.end - i.start)
        .sum()
}

pub fn free_slots(busy: &[Interval], day: Interval) -> Vec<Interval> {
    if day.is_empty() {
        return Vec::new();
    }
    let clipped: Vec<Interval> = busy
        .iter()
        .map(|b| Interval::new(b.start.max(day.start), b.end.min(day.end)))
        .collect();
    let mut free = Vec::new();
    let mut cursor = day.start;
    for b in merge(clipped) {
        if b.start > cursor {
            free.push(Interval::new(cursor, b.start));
        }
        cursor = cursor.max(b.end);
    }
    if cursor < day.end {
        free.push(Interval::new(cursor, day.end));
    }
    free
}

pub fn max_overlap(intervals: &[Interval]) -> usize {
    let mut events: Vec<(i64, i32)> = Vec::new();
    for i in intervals.iter().filter(|i| !i.is_empty()) {
        events.push((i.start, 1));
        events.push((i.end, -1));
    }
    events.sort();
    let mut current = 0i32;
    let mut best = 0i32;
    for (_, delta) in events {
        current += delta;
        best = best.max(current);
    }
    best as usize
}
