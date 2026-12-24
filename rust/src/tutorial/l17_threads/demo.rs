//! Примеры к уроку 17. Запуск: `cargo test l17_threads::demo -- --nocapture`
use std::sync::mpsc;
use std::thread;
use std::time::Duration;

#[test]
fn demo_spawn_and_join() {
    let handles: Vec<_> = (0..4).map(|i| thread::spawn(move || i * 10)).collect();
    let results: Vec<i32> = handles.into_iter().map(|h| h.join().unwrap()).collect();
    assert_eq!(results, [0, 10, 20, 30]);
}

#[test]
fn demo_move_data_into_thread() {
    let data = vec![1, 2, 3];
    let h = thread::spawn(move || data.iter().sum::<i32>());
    // println!("{data:?}"); // ошибка: data перемещён в поток
    assert_eq!(h.join().unwrap(), 6);
}

#[test]
fn demo_scoped_threads_borrow_locals() {
    let mut left = vec![1, 2, 3];
    let right = vec![10, 20];
    let total = thread::scope(|s| {
        let a = s.spawn(|| left.iter().sum::<i32>()); // заимствуем, move не нужен
        let b = s.spawn(|| right.iter().sum::<i32>());
        a.join().unwrap() + b.join().unwrap()
    });
    assert_eq!(total, 36);
    left.push(4); // после scope потоков нет, ссылки возвращены
    assert_eq!(left.len(), 4);
}

#[test]
fn demo_channel() {
    let (tx, rx) = mpsc::channel();
    let producer = {
        let tx = tx.clone();
        thread::spawn(move || {
            for i in 0..3 {
                tx.send(i).unwrap();
            }
        })
    };
    drop(tx); // ВАЖНО: иначе rx.iter() не закончится
    producer.join().unwrap();
    let got: Vec<i32> = rx.iter().collect();
    assert_eq!(got, [0, 1, 2]);
}

#[test]
fn demo_recv_timeout_and_closed_channel() {
    let (tx, rx) = mpsc::channel::<i32>();
    assert_eq!(
        rx.recv_timeout(Duration::from_millis(10)),
        Err(mpsc::RecvTimeoutError::Timeout)
    );
    drop(tx);
    assert!(rx.recv().is_err()); // все отправители закрыты
}

#[test]
fn demo_panic_in_thread_is_an_error() {
    let h = thread::spawn(|| {
        if true {
            panic!("boom");
        }
        1
    });
    let r = h.join();
    assert!(r.is_err()); // программа жива, мы увидели панику как значение
}
