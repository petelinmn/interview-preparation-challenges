use std::collections::HashMap;
use std::hash::Hash;

// ============================================================================
// РЕШЕНИЕ задачи 24. Не подглядывай, пока не попробуешь сам :)
// ============================================================================
//
// Вопросы интервьюеру: потокобезопасность (Send/Sync), достаточно ли
// дженериков (статический вызов) или нужен динамический набор (Box<dyn Fn>).
//
// Разбор.
//   - Три трейта по тому, что замыкание делает с захваченным:
//       Fn      — только читает (можно вызывать много раз, в том числе
//                 параллельно по &);
//       FnMut   — изменяет захваченное (нужен &mut при вызове);
//       FnOnce  — забирает владение (вызывается один раз).
//     Каждое Fn также FnMut и FnOnce. В аргументах берём САМЫЙ слабый трейт,
//     который нас устраивает: retry принимает FnMut (op может накапливать
//     состояние), once — FnOnce.
//   - Возвращаемое замыкание почти всегда `move`: иначе оно захватит ссылку на
//     локальную переменную, которая умрёт вместе с функцией.
//   - impl Trait в возвращаемом типе — статическая диспетчеризация, замыкание
//     остаётся безымянным конкретным типом без аллокации. Box<dyn Fn> нужен,
//     когда в одной коллекции лежат РАЗНЫЕ замыкания (Pipeline).
//   - memoize: кэш живёт внутри замыкания (move), для его изменения замыкание
//     обязано быть FnMut; ключ клонируется, значение — тоже (R: Clone).
//   - once: Option<F> + take(): переместить FnOnce из Option можно ровно один
//     раз; второй take вернёт None — отсюда «следующие вызовы -> None».
//   - retry возвращает последнюю ошибку: удобная практика «показать, чем всё
//     закончилось», а не первую.
//
// Что обычно спрашивают дальше:
//   - Send + Sync + 'static для замыканий в потоках, `dyn FnMut` в Box,
//     рекурсивные замыкания, трейт-объекты и размер замыкания.
// ============================================================================

pub fn make_adder(n: i32) -> impl Fn(i32) -> i32 {
    move |x| x + n
}

pub fn compose<A, B, C>(f: impl Fn(A) -> B, g: impl Fn(B) -> C) -> impl Fn(A) -> C {
    move |a| g(f(a))
}

pub fn counter() -> impl FnMut() -> u32 {
    let mut n = 0;
    move || {
        n += 1;
        n
    }
}

pub fn memoize<A, R>(f: impl Fn(A) -> R) -> impl FnMut(A) -> R
where
    A: Eq + Hash + Clone,
    R: Clone,
{
    let mut cache: HashMap<A, R> = HashMap::new();
    move |a| {
        if let Some(r) = cache.get(&a) {
            return r.clone();
        }
        let r = f(a.clone());
        cache.insert(a, r.clone());
        r
    }
}

pub fn retry<T, E>(attempts: u32, mut op: impl FnMut(u32) -> Result<T, E>) -> Result<T, E> {
    let attempts = attempts.max(1);
    let mut attempt = 1;
    loop {
        match op(attempt) {
            Ok(v) => return Ok(v),
            Err(e) if attempt >= attempts => return Err(e),
            Err(_) => attempt += 1,
        }
    }
}

pub fn once<R>(f: impl FnOnce() -> R) -> impl FnMut() -> Option<R> {
    let mut f = Some(f);
    move || f.take().map(|f| f())
}

pub struct Pipeline<T> {
    steps: Vec<Box<dyn Fn(T) -> T>>,
}

impl<T> Pipeline<T> {
    pub fn new() -> Self {
        Pipeline { steps: Vec::new() }
    }

    pub fn step(mut self, f: impl Fn(T) -> T + 'static) -> Self {
        self.steps.push(Box::new(f));
        self
    }

    pub fn run(&self, x: T) -> T {
        self.steps.iter().fold(x, |acc, step| step(acc))
    }

    pub fn len(&self) -> usize {
        self.steps.len()
    }
}
