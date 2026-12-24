use std::collections::VecDeque;

// ============================================================================
// РЕШЕНИЕ задачи 15. Не подглядывай, пока не попробуешь сам :)
// ============================================================================
//
// Вопросы интервьюеру: как вести себя с дубликатами минимума, нужны ли
// потокобезопасность и итерация, допустим ли Clone у элементов.
//
// Разбор.
//   - MinStack: вместе с каждым значением хранится минимум стека НА МОМЕНТ его
//     вставки. Тогда pop просто отбрасывает пару, а предыдущий минимум уже
//     лежит под ней. Дубликаты минимума безопасны: у каждого элемента своя
//     копия минимума. Цена — второй экземпляр на элемент (отсюда Clone).
//     Альтернатива без Clone: второй стек индексов или счётчик повторов.
//   - Queue: два стека. push кладёт во входной; pop берёт из выходного, а если
//     тот пуст — переливает ВЕСЬ входной в выходной (порядок разворачивается).
//     Каждый элемент переливается не более одного раза, поэтому n операций
//     стоят O(n) суммарно — амортизированное O(1). peek(&mut self), потому что
//     может понадобиться переливание.
//   - Скользящий максимум: монотонная очередь индексов, значения по которым
//     убывают. Новый элемент вытесняет справа всех меньших (они никогда не
//     станут максимумом, пока он в окне). Слева выбрасываем индекс, вышедший за
//     окно. Каждый индекс входит и выходит один раз — O(n).
//
// Что обычно спрашивают дальше:
//   - Очередь с максимумом за O(1) (то же, что MinStack на двух стеках),
//     неизменяемая очередь, deque на кольцевом буфере.
// ============================================================================

pub struct MinStack<T> {
    items: Vec<(T, T)>,
}

impl<T: Ord + Clone> MinStack<T> {
    pub fn new() -> Self {
        MinStack { items: Vec::new() }
    }

    pub fn push(&mut self, x: T) {
        let min = match self.items.last() {
            Some((_, m)) if *m < x => m.clone(),
            _ => x.clone(),
        };
        self.items.push((x, min));
    }

    pub fn pop(&mut self) -> Option<T> {
        self.items.pop().map(|(x, _)| x)
    }

    pub fn top(&self) -> Option<&T> {
        self.items.last().map(|(x, _)| x)
    }

    pub fn min(&self) -> Option<&T> {
        self.items.last().map(|(_, m)| m)
    }

    pub fn len(&self) -> usize {
        self.items.len()
    }

    pub fn is_empty(&self) -> bool {
        self.items.is_empty()
    }
}

pub struct Queue<T> {
    inbox: Vec<T>,
    outbox: Vec<T>,
}

impl<T> Queue<T> {
    pub fn new() -> Self {
        Queue {
            inbox: Vec::new(),
            outbox: Vec::new(),
        }
    }

    pub fn push(&mut self, x: T) {
        self.inbox.push(x);
    }

    fn shift(&mut self) {
        if self.outbox.is_empty() {
            while let Some(x) = self.inbox.pop() {
                self.outbox.push(x);
            }
        }
    }

    pub fn pop(&mut self) -> Option<T> {
        self.shift();
        self.outbox.pop()
    }

    pub fn peek(&mut self) -> Option<&T> {
        self.shift();
        self.outbox.last()
    }

    pub fn len(&self) -> usize {
        self.inbox.len() + self.outbox.len()
    }

    pub fn is_empty(&self) -> bool {
        self.len() == 0
    }
}

pub fn sliding_max(nums: &[i32], k: usize) -> Vec<i32> {
    if k == 0 || k > nums.len() {
        return Vec::new();
    }
    let mut result = Vec::with_capacity(nums.len() - k + 1);
    let mut window: VecDeque<usize> = VecDeque::new();
    for i in 0..nums.len() {
        if let Some(&front) = window.front() {
            if front + k <= i {
                window.pop_front();
            }
        }
        while let Some(&back) = window.back() {
            if nums[back] <= nums[i] {
                window.pop_back();
            } else {
                break;
            }
        }
        window.push_back(i);
        if i + 1 >= k {
            result.push(nums[*window.front().unwrap()]);
        }
    }
    result
}
