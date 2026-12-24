// Решение урока 2.
//
// Разбор:
//  * take_and_len: длину берём ДО того, как вернём строку в кортеж,
//    иначе после перемещения s использовать нельзя.
//  * append_owned: `mut a` в сигнатуре: параметр по значению можно сделать изменяемым.
//  * drain_all / replace_name: из `&mut` нельзя переместить значение «просто так»,
//    mem::take и mem::replace подменяют его на допустимое.
//  * first_or_default: into_iter потребляет вектор и отдаёт владение элементом.
//  * duplicate: `to_vec()` клонирует элементы; i32 дёшевы.

pub fn take_and_len(s: String) -> (String, usize) {
    let n = s.len();
    (s, n)
}

pub fn append_owned(mut a: String, b: &str) -> String {
    a.push_str(b);
    a
}

pub fn drain_all(v: &mut Vec<String>) -> Vec<String> {
    std::mem::take(v)
}

pub fn first_or_default(v: Vec<String>) -> String {
    v.into_iter().next().unwrap_or_default()
}

pub fn duplicate(v: &[i32]) -> Vec<i32> {
    v.to_vec()
}

pub fn replace_name(slot: &mut String, new: String) -> String {
    std::mem::replace(slot, new)
}
