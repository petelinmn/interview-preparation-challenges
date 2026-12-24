// ============================================================================
// Урок 2. Владение
// ============================================================================
// Проверка:  cargo test l02_ownership
//            cargo test --features solution l02_ownership

/// Вернуть строку вместе с её длиной в байтах (владение возвращается вызывающему).
pub fn take_and_len(s: String) -> (String, usize) {
    todo!()
}

/// Дописать `b` в конец `a` и вернуть результат. `a` приходит по значению,
/// копировать её не нужно: добавь в неё и верни.
pub fn append_owned(a: String, b: &str) -> String {
    todo!()
}

/// Забрать все элементы из вектора и вернуть их; исходный вектор остаётся пустым.
/// Подсказка: `std::mem::take`.
pub fn drain_all(v: &mut Vec<String>) -> Vec<String> {
    todo!()
}

/// Первый элемент вектора или пустая строка. Клонировать нельзя: вектор у тебя во владении.
/// Подсказка: `into_iter().next()`, `unwrap_or_default()`.
pub fn first_or_default(v: Vec<String>) -> String {
    todo!()
}

/// Независимая копия среза в новом `Vec`.
pub fn duplicate(v: &[i32]) -> Vec<i32> {
    todo!()
}

/// Подставить `new` в `slot` и вернуть прежнее значение.
/// Подсказка: `std::mem::replace`.
pub fn replace_name(slot: &mut String, new: String) -> String {
    todo!()
}
