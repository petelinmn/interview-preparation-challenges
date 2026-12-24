// Решение урока 1.
//
// Разбор:
//  * min_max: `first()?` выходит из функции с None на пустом срезе; fold несёт
//    пару (минимум, максимум). Паттерн `|(lo, hi), &x|` сразу разбирает кортеж и ссылку.
//  * fizzbuzz: match по кортежу остатков читается лучше цепочки if.
//  * classify: диапазонные шаблоны, компилятор проверяет, что покрыто всё.
//  * div_mod: checked_* возвращают Option, `?` пробрасывает None. Паники нет.
//  * collatz_steps: счётчик u32, значение n в u64, чтобы не переполняться.

pub fn min_max(xs: &[i32]) -> Option<(i32, i32)> {
    let first = *xs.first()?;
    Some(
        xs.iter()
            .fold((first, first), |(lo, hi), &x| (lo.min(x), hi.max(x))),
    )
}

pub fn fizzbuzz(n: u32) -> String {
    match (n % 3, n % 5) {
        (0, 0) => "FizzBuzz".to_string(),
        (0, _) => "Fizz".to_string(),
        (_, 0) => "Buzz".to_string(),
        _ => n.to_string(),
    }
}

pub fn classify(n: i32) -> &'static str {
    match n {
        i32::MIN..=-1 => "negative",
        0 => "zero",
        1..=9 => "small",
        _ => "large",
    }
}

pub fn div_mod(a: i32, b: i32) -> Option<(i32, i32)> {
    Some((a.checked_div(b)?, a.checked_rem(b)?))
}

pub fn collatz_steps(mut n: u64) -> Option<u32> {
    if n == 0 {
        return None;
    }
    let mut steps = 0;
    while n != 1 {
        n = if n % 2 == 0 { n / 2 } else { 3 * n + 1 };
        steps += 1;
    }
    Some(steps)
}
