use std::panic::{self, AssertUnwindSafe};
use std::sync::{Arc, Mutex, mpsc};
use std::thread::{self, JoinHandle};

// ============================================================================
// РЕШЕНИЕ задачи 25. Не подглядывай, пока не попробуешь сам :)
// ============================================================================
//
// Вопросы интервьюеру: ограниченная очередь (sync_channel) и что делать при
// переполнении, приоритеты, shutdown с таймаутом, метрики.
//
// Разбор.
//   - Receiver у mpsc один, а потоков много: оборачиваем в Arc<Mutex<..>>, и
//     каждый рабочий по очереди берёт задачу. Блокировка нужна ТОЛЬКО на
//     recv(): `let job = rx.lock().unwrap().recv();` — guard временного
//     значения живёт до конца этого оператора, поэтому к моменту выполнения
//     задачи мьютекс уже отпущен. Запись `while let Ok(j) = rx.lock().unwrap().recv()`
//     держала бы блокировку на ВСЁ тело цикла и сериализовала бы пул.
//   - Остановка: Drop забирает Sender (take). Когда все Sender'ы уничтожены,
//     recv() у рабочих возвращает Err, но только ПОСЛЕ того, как очередь
//     опустеет — поэтому уже поставленные задачи выполнятся (graceful drain).
//     Затем join каждого потока.
//   - Паника в задаче: catch_unwind (AssertUnwindSafe — мы не используем
//     состояние после паники) удерживает поток живым. Без этого пул тихо
//     «худел» бы при каждой панике.
//   - run_all: для каждой задачи создаётся канал результата (индекс + значение);
//     задача, запаниковавшая, не отправляет ничего (Sender закрывается при её
//     уничтожении). Собираем в вектор Option<R> по индексам.
//   - Poisoned mutex: мы не паникуем под блокировкой, но на всякий случай
//     восстанавливаемся через into_inner.
//
// Что обычно спрашивают дальше:
//   - Work stealing (rayon, crossbeam-deque), async-рантаймы и spawn_blocking,
//     ограничение очереди и backpressure.
// ============================================================================

pub type Task<R> = Box<dyn FnOnce() -> R + Send + 'static>;

type Job = Box<dyn FnOnce() + Send + 'static>;

pub struct ThreadPool {
    workers: Vec<JoinHandle<()>>,
    sender: Option<mpsc::Sender<Job>>,
}

impl ThreadPool {
    pub fn new(size: usize) -> ThreadPool {
        if size == 0 {
            panic!("size must be positive");
        }
        let (tx, rx) = mpsc::channel::<Job>();
        let rx = Arc::new(Mutex::new(rx));
        let workers = (0..size)
            .map(|_| {
                let rx = Arc::clone(&rx);
                thread::spawn(move || {
                    loop {
                        let job = {
                            let guard = rx.lock().unwrap_or_else(|e| e.into_inner());
                            guard.recv()
                        };
                        match job {
                            Ok(job) => {
                                let _ = panic::catch_unwind(AssertUnwindSafe(job));
                            }
                            Err(_) => break,
                        }
                    }
                })
            })
            .collect();
        ThreadPool {
            workers,
            sender: Some(tx),
        }
    }

    pub fn execute<F>(&self, job: F)
    where
        F: FnOnce() + Send + 'static,
    {
        self.sender
            .as_ref()
            .expect("pool is alive")
            .send(Box::new(job))
            .expect("workers are alive");
    }

    pub fn run_all<R: Send + 'static>(&self, jobs: Vec<Task<R>>) -> Vec<Option<R>> {
        let n = jobs.len();
        let (tx, rx) = mpsc::channel::<(usize, R)>();
        for (i, job) in jobs.into_iter().enumerate() {
            let tx = tx.clone();
            self.execute(move || {
                let r = job();
                let _ = tx.send((i, r));
            });
        }
        drop(tx);
        let mut results: Vec<Option<R>> = (0..n).map(|_| None).collect();
        for (i, r) in rx {
            results[i] = Some(r);
        }
        results
    }

    pub fn size(&self) -> usize {
        self.workers.len()
    }
}

impl Drop for ThreadPool {
    fn drop(&mut self) {
        drop(self.sender.take());
        for w in self.workers.drain(..) {
            let _ = w.join();
        }
    }
}
