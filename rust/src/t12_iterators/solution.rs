use std::cmp::Reverse;
use std::collections::BinaryHeap;

// ============================================================================
// РЕШЕНИЕ задачи 12. Не подглядывай, пока не попробуешь сам :)
// ============================================================================
//
// Вопросы интервьюеру: нужны ли size_hint, DoubleEndedIterator, итерация по
// ссылкам или по значениям.
//
// Разбор.
//   - Iterator — один обязательный метод next(); остальные (map, filter, take...)
//     даны бесплатно. Итераторы ленивы: ничего не вычисляется, пока потребитель
//     (collect, for, sum) не потянет значения.
//   - Fib: состояние (a, b) в Option; на переполнении checked_add даёт None,
//     последнее представимое число ещё отдаётся, а следующий вызов вернёт None.
//   - impl Trait в возврате скрывает конкретный тип цепочки адаптеров; оба
//     ветви должны иметь ОДИН тип, иначе Box<dyn Iterator>.
//   - Pairwise хранит предыдущий элемент (Clone нужен, потому что каждый
//     элемент входит в две пары). IterExt — «extension trait» с blanket-реализацией
//     для всех итераторов: так добавляют методы чужим типам.
//   - run_lengths через fold: либо расширяем последний кортеж, либо добавляем новый.
//   - top_n: куча из Reverse(x) держит n наибольших; наименьший из них — на
//     вершине и вытесняется при переполнении. Память O(n), время O(m log n).
//   - interleave: zip + остаток через chain; без индексации, поэтому нет
//     проверок границ.
//
// Что обычно спрашивают дальше:
//   - peekable, scan, flat_map, windows/chunks для срезов.
//   - Как реализовать IntoIterator для своей коллекции (три вида: &, &mut, по значению).
// ============================================================================

pub struct Fib {
    a: Option<u64>,
    b: Option<u64>,
}

impl Fib {
    pub fn new() -> Self {
        Fib {
            a: Some(0),
            b: Some(1),
        }
    }
}

impl Default for Fib {
    fn default() -> Self {
        Fib::new()
    }
}

impl Iterator for Fib {
    type Item = u64;
    fn next(&mut self) -> Option<u64> {
        let current = self.a?;
        let next = self.b;
        self.a = next;
        self.b = next.and_then(|n| current.checked_add(n));
        Some(current)
    }
}

pub fn primes() -> impl Iterator<Item = u32> {
    (2u32..).filter(|n| (2u32..).take_while(|d| d * d <= *n).all(|d| n % d != 0))
}

pub struct Pairwise<I: Iterator> {
    iter: I,
    prev: Option<I::Item>,
}

impl<I> Iterator for Pairwise<I>
where
    I: Iterator,
    I::Item: Clone,
{
    type Item = (I::Item, I::Item);
    fn next(&mut self) -> Option<Self::Item> {
        let next = self.iter.next()?;
        match self.prev.replace(next.clone()) {
            Some(prev) => Some((prev, next)),
            None => {
                let second = self.iter.next()?;
                self.prev = Some(second.clone());
                Some((next, second))
            }
        }
    }
}

pub trait IterExt: Iterator + Sized {
    fn pairwise(self) -> Pairwise<Self> {
        Pairwise {
            iter: self,
            prev: None,
        }
    }
}
impl<I: Iterator> IterExt for I {}

pub fn run_lengths<T: PartialEq + Clone>(items: &[T]) -> Vec<(T, usize)> {
    items
        .iter()
        .fold(Vec::new(), |mut runs: Vec<(T, usize)>, item| {
            match runs.last_mut() {
                Some((last, count)) if last == item => *count += 1,
                _ => runs.push((item.clone(), 1)),
            }
            runs
        })
}

pub fn top_n<I, T>(iter: I, n: usize) -> Vec<T>
where
    I: IntoIterator<Item = T>,
    T: Ord,
{
    if n == 0 {
        return Vec::new();
    }
    let mut heap = BinaryHeap::with_capacity(n + 1);
    for item in iter {
        heap.push(Reverse(item));
        if heap.len() > n {
            heap.pop();
        }
    }
    heap.into_sorted_vec()
        .into_iter()
        .map(|Reverse(x)| x)
        .collect()
}

pub fn interleave<T>(a: Vec<T>, b: Vec<T>) -> Vec<T> {
    let mut a = a.into_iter();
    let mut b = b.into_iter();
    let mut result = Vec::with_capacity(a.len() + b.len());
    loop {
        match (a.next(), b.next()) {
            (None, None) => break,
            (x, y) => {
                result.extend(x);
                result.extend(y);
            }
        }
    }
    result
}
