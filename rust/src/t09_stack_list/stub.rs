// ============================================================================
// Задача 9: односвязный список на Box
// ============================================================================
//
// Контекст. Классическая задача на владение: структура данных, где узел
// владеет следующим узлом. Нужен стек (LIFO) на связном списке.
//
// Требования (Stack<T>):
//   1. Stack::new(), is_empty(), len() — за O(1) (храни счётчик).
//   2. push(value), pop() -> Option<T>, peek() -> Option<&T>,
//      peek_mut() -> Option<&mut T>.
//   3. reverse(&mut self) — разворот на месте за O(n), без клонирования
//      значений и без лишних выделений памяти (перевешивай указатели).
//   4. iter() -> итератор по ссылкам от вершины ко дну; into_iter() по
//      значениям (impl IntoIterator for Stack<T>); iter_mut() — по &mut T.
//   5. FromIterator<T>: collect() в Stack (первый элемент оказывается на дне,
//      последний — на вершине). Debug выводи как [вершина, ..., дно] —
//      реализуй вручную через iter().
//   6. Drop НЕ должен падать по переполнению стека вызовов на длинном списке
//      (1_000_000 элементов): реализуй Drop итеративно.
//
// Подумай, прежде чем писать:
//   - Какие вопросы задать интервьюеру? (Нужен ли двусвязный? Vec быстрее —
//      зачем список? Rc<RefCell> для двусвязного?)
//   - Что такое Option<Box<Node<T>>> и Option::take()?
//   - Почему рекурсивный drop падает на длинном списке?
//   - Как «поместить» время жизни в итератор (Iter<'a, T>)?
//
// Проверка:  cargo test t09_stack_list
//            cargo test --features solution t09_stack_list   (против решения)
//
// Подсказки, если застрянешь (читай по одной):
//   1. struct Node<T> { value: T, next: Option<Box<Node<T>>> }.
//   2. push: let new = Box::new(Node { value, next: self.head.take() }).
//   3. Iter хранит Option<&'a Node<T>>; next: self.next.map(|n| { self.next = n.next.as_deref(); &n.value }).
// ============================================================================

pub struct Stack<T> {
    head: Option<Box<Node<T>>>,
    len: usize,
}

struct Node<T> {
    value: T,
    next: Option<Box<Node<T>>>,
}

pub struct Iter<'a, T> {
    next: Option<&'a Node<T>>,
}

pub struct IterMut<'a, T> {
    next: Option<&'a mut Node<T>>,
}

pub struct IntoIter<T>(Stack<T>);

impl<T> Stack<T> {
    pub fn new() -> Self {
        todo!()
    }
    pub fn is_empty(&self) -> bool {
        todo!()
    }
    pub fn len(&self) -> usize {
        todo!()
    }
    pub fn push(&mut self, value: T) {
        todo!()
    }
    pub fn pop(&mut self) -> Option<T> {
        todo!()
    }
    pub fn peek(&self) -> Option<&T> {
        todo!()
    }
    pub fn peek_mut(&mut self) -> Option<&mut T> {
        todo!()
    }
    pub fn reverse(&mut self) {
        todo!()
    }
    pub fn iter(&self) -> Iter<'_, T> {
        todo!()
    }
    pub fn iter_mut(&mut self) -> IterMut<'_, T> {
        todo!()
    }
}

impl<T> Default for Stack<T> {
    fn default() -> Self {
        Stack::new()
    }
}

impl<'a, T> Iterator for Iter<'a, T> {
    type Item = &'a T;
    fn next(&mut self) -> Option<&'a T> {
        todo!()
    }
}

impl<'a, T> Iterator for IterMut<'a, T> {
    type Item = &'a mut T;
    fn next(&mut self) -> Option<&'a mut T> {
        todo!()
    }
}

impl<T> Iterator for IntoIter<T> {
    type Item = T;
    fn next(&mut self) -> Option<T> {
        todo!()
    }
}

impl<T> IntoIterator for Stack<T> {
    type Item = T;
    type IntoIter = IntoIter<T>;
    fn into_iter(self) -> IntoIter<T> {
        todo!()
    }
}

impl<T> FromIterator<T> for Stack<T> {
    fn from_iter<I: IntoIterator<Item = T>>(iter: I) -> Self {
        todo!()
    }
}

impl<T: std::fmt::Debug> std::fmt::Debug for Stack<T> {
    fn fmt(&self, f: &mut std::fmt::Formatter<'_>) -> std::fmt::Result {
        todo!()
    }
}

impl<T> Drop for Stack<T> {
    fn drop(&mut self) {
        todo!()
    }
}
