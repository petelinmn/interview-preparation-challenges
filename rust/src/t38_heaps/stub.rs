use std::collections::BinaryHeap;

// ============================================================================
// Задача 38: BinaryHeap на практике — медиана потока, топ-K, скользящее среднее
// ============================================================================
//
// Контекст. Числа приходят потоком; хранить всё нельзя или невыгодно. Нужны
// медиана «на лету», K наибольших элементов и среднее по окну.
//
// Требования:
//   1. RunningMedian: new(), add(x: f64), median() -> Option<f64>. Две кучи
//      (нижняя половина — max-heap, верхняя — min-heap); add — O(log n),
//      median — O(1); для чётного количества — среднее двух средних. NaN
//      игнорируется. У f64 нет Ord, поэтому нужна обёртка с total_cmp.
//   2. TopK<T: Ord>: new(k), add(x: T), into_sorted_desc(self) -> Vec<T> — K
//      наибольших по убыванию. Память O(k): min-heap размера k (Reverse). k == 0
//      — всегда пусто. add — O(log k).
//   3. WindowAvg: new(size) (size < 1 -> 1), add(x: f64) -> f64 — среднее по
//      последним size значениям (по мере наполнения — по имеющимся).
//      O(1) на добавление; чтобы накопленная погрешность не росла, сумма
//      пересчитывается заново каждые size добавлений.
//   4. kth_largest(v: &[i64], k: usize) -> Option<i64> — k-й по величине
//      (k с 1), через min-heap размера k за O(n log k); k == 0 или k > len —
//      None.
//   5. merge_sorted(lists: Vec<Vec<i32>>) -> Vec<i32> — слияние нескольких
//      отсортированных списков через кучу (куча хранит (значение, индекс
//      списка, позиция)); O(N log m).
//
// Подумай, прежде чем писать:
//   - Какие вопросы задать интервьюеру? (Точная или приближённая медиана?
//     Окно или весь поток? Дубликаты?)
//   - Почему BinaryHeap в Rust — max-heap и как получить min-heap (Reverse)?
//   - Почему куча размера k, а не n, для топ-K?
//   - Как балансировать две кучи, чтобы размеры отличались не более чем на 1?
//
// Проверка:  cargo test t38_heaps
//            cargo test --features solution t38_heaps   (против решения)
//
// Подсказки, если застрянешь (читай по одной):
//   1. struct OrdF64(f64) + impl Ord через f64::total_cmp.
//   2. Вставка в медиану: в low если x <= max(low), иначе в high; затем перебалансируй.
// ============================================================================

pub struct RunningMedian {
    // TODO: поля
    _heap: BinaryHeap<i32>,
}

impl RunningMedian {
    pub fn new() -> Self {
        todo!()
    }

    pub fn add(&mut self, _x: f64) {
        todo!()
    }

    pub fn median(&self) -> Option<f64> {
        todo!()
    }
}

pub struct TopK<T: Ord> {
    // TODO: поля
    _heap: BinaryHeap<T>,
}

impl<T: Ord> TopK<T> {
    pub fn new(_k: usize) -> Self {
        todo!()
    }

    pub fn add(&mut self, _x: T) {
        todo!()
    }

    pub fn into_sorted_desc(self) -> Vec<T> {
        todo!()
    }
}

pub struct WindowAvg {
    // TODO: поля
}

impl WindowAvg {
    pub fn new(_size: usize) -> Self {
        todo!()
    }

    pub fn add(&mut self, _x: f64) -> f64 {
        todo!()
    }
}

pub fn kth_largest(_v: &[i64], _k: usize) -> Option<i64> {
    todo!()
}

pub fn merge_sorted(_lists: Vec<Vec<i32>>) -> Vec<i32> {
    todo!()
}
