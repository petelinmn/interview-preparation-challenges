// ============================================================================
// РЕШЕНИЕ задачи 29. Не подглядывай, пока не попробуешь сам :)
// ============================================================================
//
// Вопросы интервьюеру: устойчивость, ограничение по памяти, объём данных (внешняя
// сортировка), допустимы ли unsafe/in-place.
//
// Разбор.
//   - Сортировка слиянием: делим пополам, сортируем, сливаем. При равенстве
//     берём элемент из ЛЕВОЙ половины — так порядок равных сохраняется
//     (устойчивость). Память O(n), время O(n log n) гарантированно.
//   - Quickselect: как quicksort, но рекурсия идёт только в ту сторону, где
//     лежит k-й элемент: среднее O(n). Опорный — медиана из трёх (начало,
//     середина, конец): на отсортированных данных это даёт хорошее разбиение;
//     опорный по краю дал бы O(n²). Раздел трёхсторонний (меньше / равно /
//     больше), чтобы много одинаковых элементов не вырождали алгоритм.
//   - lower_bound/upper_bound: инвариант «ответ в [lo, hi]»; середина
//     вычисляется как lo + (hi - lo) / 2 (без переполнения для больших индексов).
//     Это основа «найти диапазон равных» (upper - lower) и «куда вставить».
//   - Инверсии: при слиянии, когда берём элемент из ПРАВОЙ половины, он меньше
//     всех оставшихся элементов левой — добавляем left.len() - i инверсий.
//     Счётчик u64: для 10^5 элементов инверсий до ~5·10^9 > u32.
//   - Рекурсия по глубине log n — стек не переполнится.
//
// Что обычно спрашивают дальше:
//   - Introsort/pdqsort (sort_unstable в std), сортировка слиянием на месте,
//     внешняя сортировка, куча (heapsort), radix sort.
// ============================================================================

pub fn merge_sort<T: Ord + Clone>(v: &[T]) -> Vec<T> {
    if v.len() <= 1 {
        return v.to_vec();
    }
    let mid = v.len() / 2;
    let left = merge_sort(&v[..mid]);
    let right = merge_sort(&v[mid..]);
    let mut out = Vec::with_capacity(v.len());
    let (mut i, mut j) = (0, 0);
    while i < left.len() && j < right.len() {
        if left[i] <= right[j] {
            out.push(left[i].clone());
            i += 1;
        } else {
            out.push(right[j].clone());
            j += 1;
        }
    }
    out.extend_from_slice(&left[i..]);
    out.extend_from_slice(&right[j..]);
    out
}

pub fn quick_select<T: Ord + Clone>(v: &[T], k: usize) -> Option<T> {
    if k >= v.len() {
        return None;
    }
    let mut items = v.to_vec();
    let mut k = k;
    loop {
        if items.len() == 1 {
            return Some(items.pop().expect("one element"));
        }
        let pivot = median_of_three(&items);
        let less: Vec<T> = items.iter().filter(|x| **x < pivot).cloned().collect();
        let equal_count = items.iter().filter(|x| **x == pivot).count();
        if k < less.len() {
            items = less;
        } else if k < less.len() + equal_count {
            return Some(pivot);
        } else {
            k -= less.len() + equal_count;
            items = items.iter().filter(|x| **x > pivot).cloned().collect();
        }
    }
}

fn median_of_three<T: Ord + Clone>(items: &[T]) -> T {
    let a = &items[0];
    let b = &items[items.len() / 2];
    let c = &items[items.len() - 1];
    let mut trio = [a, b, c];
    trio.sort();
    trio[1].clone()
}

pub fn lower_bound<T: Ord>(v: &[T], x: &T) -> usize {
    let (mut lo, mut hi) = (0, v.len());
    while lo < hi {
        let mid = lo + (hi - lo) / 2;
        if v[mid] < *x {
            lo = mid + 1;
        } else {
            hi = mid;
        }
    }
    lo
}

pub fn upper_bound<T: Ord>(v: &[T], x: &T) -> usize {
    let (mut lo, mut hi) = (0, v.len());
    while lo < hi {
        let mid = lo + (hi - lo) / 2;
        if v[mid] <= *x {
            lo = mid + 1;
        } else {
            hi = mid;
        }
    }
    lo
}

pub fn count_inversions(v: &[i64]) -> u64 {
    fn sort_count(v: &[i64]) -> (Vec<i64>, u64) {
        if v.len() <= 1 {
            return (v.to_vec(), 0);
        }
        let mid = v.len() / 2;
        let (left, a) = sort_count(&v[..mid]);
        let (right, b) = sort_count(&v[mid..]);
        let mut out = Vec::with_capacity(v.len());
        let mut inversions = a + b;
        let (mut i, mut j) = (0, 0);
        while i < left.len() && j < right.len() {
            if left[i] <= right[j] {
                out.push(left[i]);
                i += 1;
            } else {
                inversions += (left.len() - i) as u64;
                out.push(right[j]);
                j += 1;
            }
        }
        out.extend_from_slice(&left[i..]);
        out.extend_from_slice(&right[j..]);
        (out, inversions)
    }
    sort_count(v).1
}

pub fn is_sorted_by_key<T, K: Ord>(v: &[T], key: impl Fn(&T) -> K) -> bool {
    v.windows(2).all(|w| key(&w[0]) <= key(&w[1]))
}
