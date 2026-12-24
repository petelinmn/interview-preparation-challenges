// Решение урока 14.
//
// Разбор:
//  * Fib: два Option вместо проверки переполнения при каждом шаге: `None` в `b`
//    означает «следующее уже не влезло», а `None` в `a` — «конец». Пара сдвигается
//    так, что последнее число (F93) всё ещё выдаётся, хотя за ним F94 переполняет.
//  * sum_sq_even / word_lengths: типичный конвейер filter → map → sum/collect.
//  * top_n: у итераторов нет сортировки; копируем в Vec, сортируем по убыванию, обрезаем.
//  * running_totals: scan хранит накопленную сумму между шагами.
//  * interleave: zip даёт пары, flat_map превращает пару в два элемента;
//    хвост — из `skip(min_len)` обоих срезов (один из них пуст).
//  * run_length: идём по элементам; если значение совпало с последней серией, увеличиваем счётчик.
use super::types::*;

impl Fib {
    pub fn new() -> Self {
        Fib {
            a: Some(0),
            b: Some(1),
        }
    }
}

impl Iterator for Fib {
    type Item = u64;

    fn next(&mut self) -> Option<u64> {
        let r = self.a?;
        let next_b = self.b.and_then(|b| r.checked_add(b));
        self.a = self.b;
        self.b = next_b;
        Some(r)
    }
}

pub fn sum_sq_even(v: &[i32]) -> i32 {
    v.iter().filter(|x| *x % 2 == 0).map(|x| x * x).sum()
}

pub fn word_lengths(text: &str) -> Vec<usize> {
    text.split_whitespace().map(|w| w.chars().count()).collect()
}

pub fn top_n(v: &[i32], n: usize) -> Vec<i32> {
    let mut s = v.to_vec();
    s.sort_unstable_by(|a, b| b.cmp(a));
    s.truncate(n);
    s
}

pub fn running_totals(v: &[i32]) -> Vec<i32> {
    v.iter()
        .scan(0, |acc, &x| {
            *acc += x;
            Some(*acc)
        })
        .collect()
}

pub fn interleave(a: &[i32], b: &[i32]) -> Vec<i32> {
    let n = a.len().min(b.len());
    a.iter()
        .zip(b.iter())
        .flat_map(|(x, y)| [*x, *y])
        .chain(a.iter().skip(n).copied())
        .chain(b.iter().skip(n).copied())
        .collect()
}

pub fn run_length(v: &[i32]) -> Vec<(i32, usize)> {
    let mut out: Vec<(i32, usize)> = Vec::new();
    for &x in v {
        match out.last_mut() {
            Some((val, count)) if *val == x => *count += 1,
            _ => out.push((x, 1)),
        }
    }
    out
}

pub fn partition_even_odd(v: &[i32]) -> (Vec<i32>, Vec<i32>) {
    v.iter().copied().partition(|x| x % 2 == 0)
}
