use std::sync::mpsc;
use std::sync::{Arc, Mutex};
use std::thread;

// ============================================================================
// РЕШЕНИЕ задачи 5. Не подглядывай, пока не попробуешь сам :)
// ============================================================================
//
// Вопросы интервьюеру:
//   - Сколько данных и сколько ядер? Для настоящего кода берут rayon
//     (par_iter().map(..).sum()); здесь показываем механику.
//
// Разбор.
//   - Send — значение можно передать в другой поток, Sync — на него можно
//     ссылаться из нескольких потоков. Rc не Send (счётчик ссылок без атомарности),
//     поэтому компилятор отвергает его в spawn. Arc — атомарный аналог.
//   - thread::scope гарантирует, что все потоки завершатся до выхода из
//     scope, поэтому замыкания могут брать &data без 'static и без Arc.
//   - Лучше посчитать локальные суммы в потоках и сложить в конце: общий
//     Mutex<usize> сериализует работу и проигрывает. В count_words_shared
//     он оставлен по условию, чтобы показать Arc<Mutex<_>>.
//   - Разделение: chunk_size = ceil(len / workers); при workers > len кусков
//     просто получается len штук (по одному элементу).
//   - Канал: rx.iter() завершается, когда закрыты ВСЕ Sender. Исходный tx
//     остаётся у главного потока, поэтому его нужно drop-нуть, иначе
//     приёмник зависнет навсегда — типичная ошибка.
//   - join().unwrap() пробрасывает панику рабочего потока в вызывающий.
//
// Что обычно спрашивают дальше:
//   - Когда нужны atomics, RwLock, Condvar? Что такое deadlock и poisoning?
//   - Чем mpsc отличается от crossbeam-channel; зачем sync_channel?
// ============================================================================

pub fn parallel_sum_squares(data: &[u64], workers: usize) -> u64 {
    if data.is_empty() {
        return 0;
    }
    let workers = workers.max(1);
    let chunk_size = data.len().div_ceil(workers);

    thread::scope(|scope| {
        let handles: Vec<_> = data
            .chunks(chunk_size)
            .map(|chunk| scope.spawn(move || chunk.iter().map(|x| x * x).sum::<u64>()))
            .collect();
        handles.into_iter().map(|h| h.join().unwrap()).sum()
    })
}

pub fn count_words_shared(texts: Vec<String>) -> usize {
    let counter = Arc::new(Mutex::new(0usize));

    let handles: Vec<_> = texts
        .into_iter()
        .map(|text| {
            let counter = Arc::clone(&counter);
            thread::spawn(move || {
                let words = text.split_whitespace().count();
                *counter.lock().unwrap() += words;
            })
        })
        .collect();

    for handle in handles {
        handle.join().unwrap();
    }
    let total = *counter.lock().unwrap();
    total
}

pub fn collect_with_channel(n: usize) -> Vec<usize> {
    let (tx, rx) = mpsc::channel();

    for i in 0..n {
        let tx = tx.clone();
        thread::spawn(move || {
            tx.send(i * i).unwrap();
        });
    }
    drop(tx);

    let mut result: Vec<usize> = rx.iter().collect();
    result.sort_unstable();
    result
}
