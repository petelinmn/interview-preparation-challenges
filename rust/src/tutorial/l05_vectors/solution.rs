// Решение урока 5.
//
// Разбор:
//  * remove_at: проверяем границы сами (`i < len`), Vec::remove паникует.
//  * chunk: chunks() не принимает 0 (паника), поэтому ранний выход.
//  * dedup_consecutive: копия + Vec::dedup, который убирает только соседние равные.
//  * rotate_by: срез умеет rotate_left; делим по модулю, иначе паника при k > len.
//  * insert_sorted: partition_point находит первую позицию, где x < элемент
//    ложно для всех равных, то есть вставка ПОСЛЕ равных; поиск за O(log n).
//  * window_sums: windows(0) тоже паникует, поэтому проверка w == 0.

pub fn remove_at(v: &mut Vec<i32>, i: usize) -> Option<i32> {
    if i < v.len() { Some(v.remove(i)) } else { None }
}

pub fn chunk(v: &[i32], n: usize) -> Vec<Vec<i32>> {
    if n == 0 {
        return Vec::new();
    }
    v.chunks(n).map(|c| c.to_vec()).collect()
}

pub fn dedup_consecutive(v: &[i32]) -> Vec<i32> {
    let mut out = v.to_vec();
    out.dedup();
    out
}

pub fn rotate_by(v: &mut [i32], k: usize) {
    if v.is_empty() {
        return;
    }
    let k = k % v.len();
    v.rotate_left(k);
}

pub fn filter_even(v: &[i32]) -> Vec<i32> {
    v.iter().copied().filter(|x| x % 2 == 0).collect()
}

pub fn insert_sorted(v: &mut Vec<i32>, x: i32) {
    let pos = v.partition_point(|&e| e <= x);
    v.insert(pos, x);
}

pub fn window_sums(v: &[i32], w: usize) -> Vec<i32> {
    if w == 0 || w > v.len() {
        return Vec::new();
    }
    v.windows(w).map(|win| win.iter().sum()).collect()
}
