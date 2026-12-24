use std::cmp::{Ordering, Reverse};
use std::collections::BinaryHeap;

// ============================================================================
// РЕШЕНИЕ задачи 38. Не подглядывай, пока не попробуешь сам :)
// ============================================================================
//
// Вопросы интервьюеру: точная или приближённая медиана (t-digest), окно или
// весь поток, дубликаты, нужна ли потокобезопасность, объёмы.
//
// Разбор.
//   - BinaryHeap<T> — max-куча: pop возвращает наибольший. min-куча — это
//     BinaryHeap<Reverse<T>>.
//   - Медиана: нижняя половина в max-куче `low`, верхняя в min-куче `high`;
//     корни — два средних элемента. Инвариант: len(low) == len(high) или
//     len(low) == len(high) + 1. Вставка: x <= max(low) — в low, иначе в
//     high; затем перебрасываем корень из большей кучи, если размеры
//     разошлись. add O(log n), median O(1).
//   - f64 не реализует Ord (NaN несравним), поэтому в куче нужна обёртка с
//     total_cmp; а NaN из потока лучше отбросить заранее — иначе он
//     «испортит» смысл порядка.
//   - Топ-K: куча размера k из МИНИМАЛЬНЫХ из лучших (Reverse). Новый элемент
//     больше корня (наименьшего из лучших) — вытесняет его: O(log k) вместо
//     O(log n) и O(k) памяти. Хранение всех n элементов было бы бессмысленно.
//   - Скользящее среднее: кольцевой буфер и сумма; вычитание старого значения
//     в f64 накапливает ошибку (особенно после огромных значений), поэтому раз
//     в `size` добавлений сумму пересчитываем с нуля.
//   - kth_largest — тот же TopK(k): корень min-кучи размера k и есть k-й по
//     величине.
//   - merge_sorted: в куче по одному «кандидату» от каждого списка:
//     (значение, номер списка, позиция). Pop — минимум, затем в кучу
//     добавляется следующий элемент того же списка. O(N log m), память O(m).
//
// Что обычно спрашивают дальше:
//   - Индексируемая куча с decrease-key, медиана скользящего окна (две кучи с
//     ленивым удалением), t-digest, reservoir sampling.
// ============================================================================

#[derive(Debug, Clone, Copy, PartialEq)]
struct OrdF64(f64);

impl Eq for OrdF64 {}

impl PartialOrd for OrdF64 {
    fn partial_cmp(&self, other: &Self) -> Option<Ordering> {
        Some(self.cmp(other))
    }
}

impl Ord for OrdF64 {
    fn cmp(&self, other: &Self) -> Ordering {
        self.0.total_cmp(&other.0)
    }
}

pub struct RunningMedian {
    low: BinaryHeap<OrdF64>,
    high: BinaryHeap<Reverse<OrdF64>>,
}

impl RunningMedian {
    pub fn new() -> Self {
        RunningMedian {
            low: BinaryHeap::new(),
            high: BinaryHeap::new(),
        }
    }

    pub fn add(&mut self, x: f64) {
        if x.is_nan() {
            return;
        }
        let v = OrdF64(x);
        match self.low.peek() {
            Some(&top) if v > top => self.high.push(Reverse(v)),
            _ => self.low.push(v),
        }
        if self.low.len() > self.high.len() + 1 {
            let moved = self.low.pop().expect("non-empty");
            self.high.push(Reverse(moved));
        } else if self.high.len() > self.low.len() {
            let Reverse(moved) = self.high.pop().expect("non-empty");
            self.low.push(moved);
        }
    }

    pub fn median(&self) -> Option<f64> {
        let low = self.low.peek()?;
        if self.low.len() > self.high.len() {
            Some(low.0)
        } else {
            let Reverse(high) = self.high.peek().expect("sizes are balanced");
            Some((low.0 + high.0) / 2.0)
        }
    }
}

pub struct TopK<T: Ord> {
    k: usize,
    heap: BinaryHeap<Reverse<T>>,
}

impl<T: Ord> TopK<T> {
    pub fn new(k: usize) -> Self {
        TopK {
            k,
            heap: BinaryHeap::new(),
        }
    }

    pub fn add(&mut self, x: T) {
        if self.k == 0 {
            return;
        }
        if self.heap.len() < self.k {
            self.heap.push(Reverse(x));
        } else if let Some(mut smallest) = self.heap.peek_mut() {
            if x > smallest.0 {
                *smallest = Reverse(x);
            }
        }
    }

    pub fn into_sorted_desc(self) -> Vec<T> {
        self.heap
            .into_sorted_vec()
            .into_iter()
            .map(|Reverse(x)| x)
            .collect()
    }
}

pub struct WindowAvg {
    buf: Vec<f64>,
    next: usize,
    count: usize,
    sum: f64,
    adds: usize,
}

impl WindowAvg {
    pub fn new(size: usize) -> Self {
        WindowAvg {
            buf: vec![0.0; size.max(1)],
            next: 0,
            count: 0,
            sum: 0.0,
            adds: 0,
        }
    }

    pub fn add(&mut self, x: f64) -> f64 {
        if self.count == self.buf.len() {
            self.sum -= self.buf[self.next];
        } else {
            self.count += 1;
        }
        self.buf[self.next] = x;
        self.sum += x;
        self.next = (self.next + 1) % self.buf.len();
        self.adds += 1;
        if self.adds % self.buf.len() == 0 {
            self.sum = self.buf[..self.count].iter().sum();
        }
        self.sum / self.count as f64
    }
}

pub fn kth_largest(v: &[i64], k: usize) -> Option<i64> {
    if k == 0 || k > v.len() {
        return None;
    }
    let mut heap: BinaryHeap<Reverse<i64>> = BinaryHeap::with_capacity(k);
    for &x in v {
        if heap.len() < k {
            heap.push(Reverse(x));
        } else if let Some(mut smallest) = heap.peek_mut() {
            if x > smallest.0 {
                *smallest = Reverse(x);
            }
        }
    }
    heap.peek().map(|Reverse(x)| *x)
}

pub fn merge_sorted(lists: Vec<Vec<i32>>) -> Vec<i32> {
    let total: usize = lists.iter().map(Vec::len).sum();
    let mut out = Vec::with_capacity(total);
    let mut heap: BinaryHeap<Reverse<(i32, usize, usize)>> = BinaryHeap::new();
    for (i, list) in lists.iter().enumerate() {
        if let Some(&first) = list.first() {
            heap.push(Reverse((first, i, 0)));
        }
    }
    while let Some(Reverse((value, list, pos))) = heap.pop() {
        out.push(value);
        if let Some(&next) = lists[list].get(pos + 1) {
            heap.push(Reverse((next, list, pos + 1)));
        }
    }
    out
}
