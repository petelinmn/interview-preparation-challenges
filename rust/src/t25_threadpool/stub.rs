use std::sync::mpsc;
use std::thread::JoinHandle;

// ============================================================================
// Задача 25: пул потоков на каналах mpsc
// ============================================================================
//
// Контекст. Создавать поток на каждую задачу дорого и неограниченно опасно.
// Нужен пул фиксированного размера, который берёт задачи из общей очереди.
//
// Требования (ThreadPool):
//   1. ThreadPool::new(size) запускает size потоков; size == 0 ->
//      panic!("size must be positive").
//   2. execute(&self, job) принимает F: FnOnce() + Send + 'static и ставит её в
//      очередь; не блокирует вызывающего.
//   3. Задачи выполняются параллельно (до size одновременно), порядок начала —
//      FIFO.
//   4. Корректное завершение: при Drop пул ДОЖИДАЕТСЯ всех уже поставленных в
//      очередь задач, затем останавливает потоки и join-ит их. Новые задачи
//      после Drop невозможны (пул уничтожен).
//   5. Паника внутри задачи НЕ убивает рабочий поток: задача считается
//      проваленной, поток берёт следующую (std::panic::catch_unwind).
//   6. run_all<R: Send + 'static>(&self, jobs: Vec<Task<R>>) -> Vec<Option<R>>:
//      выполняет задачи на пуле и возвращает результаты В ПОРЯДКЕ jobs; None,
//      если задача запаниковала. Блокируется до завершения всех.
//      Task<R> = Box<dyn FnOnce() -> R + Send + 'static>.
//   7. size(&self) -> usize.
//
// Подумай, прежде чем писать:
//   - Какие вопросы задать интервьюеру? (Ограниченная очередь? Приоритеты?
//     Что делать при переполнении? Нужен ли shutdown с таймаутом?)
//   - Как несколько потоков читают из одного Receiver? (Arc<Mutex<Receiver>>)
//   - Почему закрытие Sender — естественный сигнал остановки?
//   - Почему нельзя держать блокировку Mutex во время выполнения задачи?
//
// Проверка:  cargo test t25_threadpool
//            cargo test --features solution t25_threadpool   (против решения)
//
// Подсказки, если застрянешь (читай по одной):
//   1. Job = Box<dyn FnOnce() + Send + 'static>; канал mpsc::channel::<Job>().
//   2. Рабочий: loop { let job = rx.lock().unwrap().recv(); match job { Ok(j) => ..., Err(_) => break } } —
//      но ВНИМАНИЕ: guard живёт до конца оператора; выполняй задачу после него.
//   3. В Drop: take() у Option<Sender>, затем join всех JoinHandle.
// ============================================================================

pub type Task<R> = Box<dyn FnOnce() -> R + Send + 'static>;

pub struct ThreadPool {
    // TODO: поля
    _workers: Vec<JoinHandle<()>>,
    _sender: Option<mpsc::Sender<Box<dyn FnOnce() + Send + 'static>>>,
}

impl ThreadPool {
    pub fn new(_size: usize) -> ThreadPool {
        todo!()
    }

    pub fn execute<F>(&self, _job: F)
    where
        F: FnOnce() + Send + 'static,
    {
        todo!()
    }

    pub fn run_all<R: Send + 'static>(&self, _jobs: Vec<Task<R>>) -> Vec<Option<R>> {
        todo!()
    }

    pub fn size(&self) -> usize {
        todo!()
    }
}

impl Drop for ThreadPool {
    fn drop(&mut self) {
        // TODO: закрыть канал и дождаться потоков
    }
}
