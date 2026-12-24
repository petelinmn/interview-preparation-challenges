use std::collections::VecDeque;

// ============================================================================
// Задача 15: структуры на двух стеках — MinStack, Queue и скользящий максимум
// ============================================================================
//
// Контекст. Классика собеседований: «сделай стек, который за O(1) отдаёт
// минимум», «сделай очередь из двух стеков», «найди максимум в каждом окне».
//
// Требования:
//   1. MinStack<T: Ord + Clone>: new(), push(x), pop() -> Option<T>,
//      top() -> Option<&T>, min() -> Option<&T>, len(), is_empty().
//      ВСЕ операции — O(1). min() после pop() должен вернуть предыдущий минимум.
//   2. Queue<T>: очередь FIFO на ДВУХ Vec (входной и выходной стек).
//      new(), push(x), pop() -> Option<T>, peek(&mut self) -> Option<&T>,
//      len(), is_empty(). Амортизированно O(1): элементы переносятся из
//      входного стека в выходной только когда выходной пуст.
//   3. sliding_max(nums: &[i32], k: usize) -> Vec<i32>: максимум в каждом окне
//      длины k за O(n) (монотонная очередь на VecDeque). k == 0 или
//      k > nums.len() — пустой вектор.
//
// Подумай, прежде чем писать:
//   - Какие вопросы задать интервьюеру? (Дубликаты минимума? Пустые структуры?
//     Допустим ли Clone?)
//   - Почему pop() из очереди амортизированно O(1), хотя один pop может стоить O(n)?
//   - Почему peek() у Queue принимает &mut self?
//   - Что хранить в монотонной очереди: значения или индексы?
//
// Проверка:  cargo test t15_two_stacks
//            cargo test --features solution t15_two_stacks   (против решения)
//
// Подсказки, если застрянешь (читай по одной):
//   1. MinStack: храни пары (значение, минимум на этот момент).
//   2. Queue: вытащить всё из inbox и положить в outbox переворачивает порядок.
//   3. sliding_max: в деке индексы, значения по ним убывают; слева — максимум.
// ============================================================================

pub struct MinStack<T> {
    // TODO: поля
    _marker: std::marker::PhantomData<T>,
}

impl<T: Ord + Clone> MinStack<T> {
    pub fn new() -> Self {
        todo!()
    }
    pub fn push(&mut self, _x: T) {
        todo!()
    }
    pub fn pop(&mut self) -> Option<T> {
        todo!()
    }
    pub fn top(&self) -> Option<&T> {
        todo!()
    }
    pub fn min(&self) -> Option<&T> {
        todo!()
    }
    pub fn len(&self) -> usize {
        todo!()
    }
    pub fn is_empty(&self) -> bool {
        todo!()
    }
}

pub struct Queue<T> {
    // TODO: поля
    _marker: std::marker::PhantomData<T>,
}

impl<T> Queue<T> {
    pub fn new() -> Self {
        todo!()
    }
    pub fn push(&mut self, _x: T) {
        todo!()
    }
    pub fn pop(&mut self) -> Option<T> {
        todo!()
    }
    pub fn peek(&mut self) -> Option<&T> {
        todo!()
    }
    pub fn len(&self) -> usize {
        todo!()
    }
    pub fn is_empty(&self) -> bool {
        todo!()
    }
}

pub fn sliding_max(_nums: &[i32], _k: usize) -> Vec<i32> {
    let _ = VecDeque::<usize>::new();
    todo!()
}
