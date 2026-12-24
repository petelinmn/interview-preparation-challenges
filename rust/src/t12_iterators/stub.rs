// ============================================================================
// Задача 12: свои итераторы и адаптеры
// ============================================================================
//
// Контекст. Итераторы — основа идиоматичного Rust. Нужно уметь писать
// собственные и сочетать стандартные.
//
// Требования:
//   1. struct Fib — бесконечный итератор чисел Фибоначчи (0, 1, 1, 2, 3, ...)
//      типа u64. На переполнении итератор ЗАКАНЧИВАЕТСЯ (None), а не паникует
//      (используй checked_add). Fib::new().
//   2. fn primes() -> impl Iterator<Item = u32> — бесконечные простые числа
//      (2, 3, 5, 7, ...), ленивое решето/перебор без заранее заданного предела.
//   3. struct Pairwise<I: Iterator> с методом-расширением pairwise() для любого
//      итератора через трейт IterExt: [1,2,3].iter().pairwise() ->
//      (1,2), (2,3). Элементы Clone. Для одного или нуля элементов — пусто.
//   4. fn run_lengths<T: PartialEq + Clone>(items: &[T]) -> Vec<(T, usize)>:
//      "aaabcc" -> [(a,3),(b,1),(c,2)], реализуй через итераторы без
//      индексных циклов (fold или собственный итератор).
//   5. fn top_n<I, T>(iter: I, n: usize) -> Vec<T> где T: Ord: n наибольших по
//      убыванию, память O(n) (не собирай весь итератор в Vec!) — используй
//      BinaryHeap с Reverse.
//   6. fn interleave<T>(a: Vec<T>, b: Vec<T>) -> Vec<T>: a0, b0, a1, b1, ...;
//      лишние элементы длинного вектора — в конец. Без индексов.
//
// Подумай, прежде чем писать:
//   - Какие вопросы задать интервьюеру? (Нужен ли DoubleEndedIterator,
//      ExactSizeIterator? Ссылки или значения?)
//   - Чем лениво (lazy) отличается от жадного? Что делает collect()?
//   - Как работает `impl Trait` в позиции возврата и почему нельзя вернуть
//      разные типы итераторов из if/else без Box<dyn Iterator>?
//   - Что такое IntoIterator и как for использует его?
//
// Проверка:  cargo test t12_iterators
//            cargo test --features solution t12_iterators   (против решения)
//
// Подсказки, если застрянешь (читай по одной):
//   1. Fib хранит (a, b) и в next возвращает a, сдвигая пару.
//   2. primes: (2..).filter(|n| (2..).take_while(|d| d*d <= *n).all(|d| n % d != 0)).
//   3. top_n: при размере кучи > n удаляй минимум (куча Reverse хранит наименьшие сверху).
// ============================================================================

pub struct Fib {
    a: Option<u64>,
    b: Option<u64>,
}

impl Fib {
    pub fn new() -> Self {
        todo!()
    }
}

impl Iterator for Fib {
    type Item = u64;
    fn next(&mut self) -> Option<u64> {
        todo!()
    }
}

pub fn primes() -> impl Iterator<Item = u32> {
    std::iter::empty()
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
        todo!()
    }
}

pub trait IterExt: Iterator + Sized {
    fn pairwise(self) -> Pairwise<Self> {
        todo!()
    }
}
impl<I: Iterator> IterExt for I {}

pub fn run_lengths<T: PartialEq + Clone>(items: &[T]) -> Vec<(T, usize)> {
    todo!()
}

pub fn top_n<I, T>(iter: I, n: usize) -> Vec<T>
where
    I: IntoIterator<Item = T>,
    T: Ord,
{
    todo!()
}

pub fn interleave<T>(a: Vec<T>, b: Vec<T>) -> Vec<T> {
    todo!()
}
