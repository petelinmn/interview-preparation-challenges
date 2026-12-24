// Решение урока 3.
//
// Разбор:
//  * Везде, где функция не должна владеть данными, берём ссылку: &str, &[T], &mut.
//  * first_word возвращает срез исходной строки (никакой аллокации): время жизни
//    результата выводится из единственного входного параметра (lifetime elision).
//  * longest нужна явная 'a: два входа, компилятор сам не знает, какой вернётся.
//  * largest возвращает Option<&i32>: ссылка внутрь среза, пока срез жив.

pub fn add_suffix(s: &mut String, suffix: &str) {
    s.push_str(suffix);
}

pub fn longest<'a>(a: &'a str, b: &'a str) -> &'a str {
    if b.len() > a.len() { b } else { a }
}

pub fn first_word(s: &str) -> &str {
    s.split_whitespace().next().unwrap_or("")
}

pub fn swap_ends(v: &mut [i32]) {
    let n = v.len();
    if n >= 2 {
        v.swap(0, n - 1);
    }
}

pub fn split_pair(s: &str, sep: char) -> Option<(&str, &str)> {
    s.split_once(sep)
}

pub fn increment_all(v: &mut [i32]) {
    for x in v.iter_mut() {
        *x += 1;
    }
}

pub fn largest(v: &[i32]) -> Option<&i32> {
    v.iter().max()
}
