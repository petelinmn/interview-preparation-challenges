use std::collections::HashMap;
use std::hash::Hash;

// ============================================================================
// Задача 24: замыкания — Fn, FnMut, FnOnce, impl Trait и Box<dyn Fn>
// ============================================================================
//
// Контекст. Замыкания — основа API на итераторах, обратных вызовов и ленивых
// вычислений. Нужно уметь принимать, хранить и возвращать их, понимая, какой
// из трёх трейтов подходит.
//
// Требования:
//   1. make_adder(n: i32) -> impl Fn(i32) -> i32: прибавляет n.
//   2. compose(f, g) -> impl Fn(A) -> C: сначала f, потом g (g(f(x))).
//   3. counter() -> impl FnMut() -> u32: каждый вызов возвращает 1, 2, 3, ...
//      Состояние независимо у каждого счётчика.
//   4. memoize(f: impl Fn(A) -> R) -> impl FnMut(A) -> R, A: Eq + Hash + Clone,
//      R: Clone: f вызывается не более одного раза для одинакового аргумента.
//   5. retry(attempts: u32, op: impl FnMut(u32) -> Result<T, E>) -> Result<T, E>:
//      вызывает op с номером попытки (с 1) до первого успеха; после
//      исчерпания попыток возвращает ПОСЛЕДНЮЮ ошибку. attempts == 0 считается
//      как 1 (хотя бы одна попытка).
//   6. once(f: impl FnOnce() -> R) -> impl FnMut() -> Option<R>: первый вызов
//      выполняет f и возвращает Some(результат), следующие — None.
//   7. Pipeline<T>: хранит шаги Box<dyn Fn(T) -> T>. new(), step(self,
//      f: impl Fn(T) -> T + 'static) -> Self, run(&self, x: T) -> T
//      (применяет шаги по порядку), len(). Пустой конвейер возвращает вход.
//
// Подумай, прежде чем писать:
//   - Какие вопросы задать интервьюеру? (Нужна ли потокобезопасность — Send +
//     Sync? Можно ли ограничиться дженериками, без Box?)
//   - Чем Fn отличается от FnMut и FnOnce (по тому, что замыкание делает с
//     захваченным)? Какой трейт брать в аргументе — самый «слабый» из
//     подходящих.
//   - Когда нужен `move`? Почему возвращаемое замыкание обычно `move`?
//   - impl Fn против Box<dyn Fn>: статическая и динамическая диспетчеризация.
//
// Проверка:  cargo test t24_closures
//            cargo test --features solution t24_closures   (против решения)
//
// Подсказки, если застрянешь (читай по одной):
//   1. memoize: HashMap<A, R> внутри замыкания, захваченный через move.
//   2. once: храни Option<F> и вызывай take().
// ============================================================================

pub fn make_adder(_n: i32) -> impl Fn(i32) -> i32 {
    |x| x
}

pub fn compose<A, B, C>(_f: impl Fn(A) -> B, _g: impl Fn(B) -> C) -> impl Fn(A) -> C {
    |_a: A| -> C { todo!() }
}

pub fn counter() -> impl FnMut() -> u32 {
    || todo!()
}

pub fn memoize<A, R>(_f: impl Fn(A) -> R) -> impl FnMut(A) -> R
where
    A: Eq + Hash + Clone,
    R: Clone,
{
    let _: HashMap<A, R> = HashMap::new();
    |_a: A| -> R { todo!() }
}

pub fn retry<T, E>(_attempts: u32, _op: impl FnMut(u32) -> Result<T, E>) -> Result<T, E> {
    todo!()
}

pub fn once<R>(_f: impl FnOnce() -> R) -> impl FnMut() -> Option<R> {
    || todo!()
}

pub struct Pipeline<T> {
    // TODO: поля
    _marker: std::marker::PhantomData<T>,
}

impl<T> Pipeline<T> {
    pub fn new() -> Self {
        todo!()
    }

    pub fn step(self, _f: impl Fn(T) -> T + 'static) -> Self {
        todo!()
    }

    pub fn run(&self, _x: T) -> T {
        todo!()
    }

    pub fn len(&self) -> usize {
        todo!()
    }
}
