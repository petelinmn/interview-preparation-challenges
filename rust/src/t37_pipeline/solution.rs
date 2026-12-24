use std::sync::mpsc;
use std::thread::{self, JoinHandle};

// ============================================================================
// РЕШЕНИЕ задачи 37. Не подглядывай, пока не попробуешь сам :)
// ============================================================================
//
// Вопросы интервьюеру: порядок, параллелизм внутри стадии, обработка ошибок
// (остановка или пропуск элемента), размер буфера, бесконечный поток.
//
// Разбор.
//   - Каждая стадия — поток с циклом `for item in rx`: цикл заканчивается сам,
//     когда все Sender'ы закрыты. Поэтому «конец данных» передаётся вниз по
//     конвейеру закрытием каналов: источник отправил всё и завершился ->
//     канал 0 закрылся -> стадия 0 вышла и дропнула свой Sender -> и так
//     далее до последнего канала.
//   - Остановка ВВЕРХ при панике: если стадия умерла, её Receiver уничтожен, и
//     send у предыдущей стадии возвращает Err — она выходит из цикла. Так весь
//     конвейер разматывается без зависших потоков и без специальных флагов.
//   - sync_channel(buffer) ограничивает очередь: send блокируется, когда
//     буфер полон — это обратное давление (backpressure). Unbounded channel
//     молча копил бы данные, если потребитель медленнее.
//   - Результаты собираем в вызывающем потоке из Receiver последнего канала.
//   - Определение паники: JoinHandle::join() возвращает Err у паникующего
//     потока. Присоединяем стадии по порядку и берём минимальный индекс.
//   - Порядок сохраняется, потому что у каждой стадии ровно один поток и FIFO-
//     каналы. Параллелизм — между стадиями (конвейерный), а не внутри.
//   - Замыкание стадии — Fn + Send + 'static: переезжает в поток; общее
//     состояние должно быть потокобезопасным.
//
// Что обычно спрашивают дальше:
//   - Параллельные стадии с восстановлением порядка (нумерация + буфер),
//     crossbeam-channel, rayon, async-потоки (Stream), cancellation token.
// ============================================================================

pub type Stage<T> = Box<dyn Fn(T) -> T + Send + 'static>;

#[derive(Debug, PartialEq, Eq)]
pub enum PipelineError {
    StagePanicked(usize),
}

pub fn map_stage<T>(f: impl Fn(T) -> T + Send + 'static) -> Stage<T> {
    Box::new(f)
}

pub fn run_pipeline<T: Send + 'static>(
    input: Vec<T>,
    stages: Vec<Stage<T>>,
    buffer: usize,
) -> Result<Vec<T>, PipelineError> {
    if stages.is_empty() {
        return Ok(input);
    }
    let cap = buffer.max(1);
    let (first_tx, mut rx) = mpsc::sync_channel::<T>(cap);

    let source: JoinHandle<()> = thread::spawn(move || {
        for item in input {
            if first_tx.send(item).is_err() {
                break;
            }
        }
    });

    let mut handles: Vec<JoinHandle<()>> = Vec::with_capacity(stages.len());
    for stage in stages {
        let (tx, next_rx) = mpsc::sync_channel::<T>(cap);
        let this_rx = std::mem::replace(&mut rx, next_rx);
        handles.push(thread::spawn(move || {
            for item in this_rx {
                if tx.send(stage(item)).is_err() {
                    break;
                }
            }
        }));
    }

    let results: Vec<T> = rx.iter().collect();
    drop(rx);

    let _ = source.join();
    let mut first_panic = None;
    for (i, h) in handles.into_iter().enumerate() {
        if h.join().is_err() && first_panic.is_none() {
            first_panic = Some(i);
        }
    }
    match first_panic {
        Some(k) => Err(PipelineError::StagePanicked(k)),
        None => Ok(results),
    }
}
