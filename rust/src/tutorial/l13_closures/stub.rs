// ============================================================================
// Урок 13. Замыкания
// ============================================================================
// Проверка:  cargo test l13_closures
//            cargo test --features solution l13_closures
// В заготовках, возвращающих `impl Fn...`, стоят замыкания-заглушки: просто
// замени тело замыкания на настоящее.

/// Функция, прибавляющая `n`: `make_adder(3)(4) == 7`. Нужен `move`.
pub fn make_adder(n: i32) -> impl Fn(i32) -> i32 {
    move |x| todo!()
}

/// Счётчик: каждый вызов возвращает 1, 2, 3, ... Состояние хранится в замыкании (FnMut).
pub fn make_counter() -> impl FnMut() -> u32 {
    || todo!()
}

/// Композиция: `compose(f, g)(x) == g(f(x))`.
pub fn compose<A, B, C>(f: impl Fn(A) -> B, g: impl Fn(B) -> C) -> impl Fn(A) -> C {
    move |a| todo!()
}

/// Применить `f` к `x` ровно `n` раз: `apply_n(|x| x * 2, 3, 1) == 8`; n = 0 → `x`.
pub fn apply_n(f: impl Fn(i32) -> i32, n: usize, x: i32) -> i32 {
    todo!()
}

/// Бинарная операция по имени: "add", "sub", "mul". Неизвестное имя → `None`.
pub fn calculator(op: &str) -> Option<Box<dyn Fn(i32, i32) -> i32>> {
    todo!()
}

/// Вызвать `f` до `attempts` раз; вернуть первый `Ok`, а если все попытки неудачны, то
/// последнюю ошибку. `attempts == 0` считается как 1 (хотя бы один вызов).
pub fn retry<T, E, F: FnMut() -> Result<T, E>>(attempts: usize, mut f: F) -> Result<T, E> {
    todo!()
}

/// Значение из `Option` или результат `make()`, вызываемый ТОЛЬКО если значения нет.
pub fn with_default<T>(opt: Option<T>, make: impl FnOnce() -> T) -> T {
    todo!()
}

/// Сортировка по убыванию ключа `key(x)`. Элементы с равным ключом сохраняют порядок
/// (стабильная). Подсказка: `sort_by_key` и `std::cmp::Reverse`.
pub fn sort_desc_by<T, K: Ord>(v: &mut [T], key: impl Fn(&T) -> K) {
    todo!()
}

/// Обернуть дорогую функцию кэшем: на повторный аргумент `f` не вызывается.
pub fn memoize(f: impl Fn(u64) -> u64) -> impl FnMut(u64) -> u64 {
    |x| todo!()
}
