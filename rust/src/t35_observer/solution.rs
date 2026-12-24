use std::cell::RefCell;
use std::rc::{Rc, Weak};

// ============================================================================
// РЕШЕНИЕ задачи 35. Не подглядывай, пока не попробуешь сам :)
// ============================================================================
//
// Вопросы интервьюеру: потоки (Arc<Mutex> / каналы), порядок и гарантии
// доставки, приоритеты, что делать при панике подписчика, нужен ли async.
//
// Разбор.
//   - Издатель хранит Weak<dyn Observer<E>>: слабая ссылка не продлевает жизнь
//     подписчика. Сильные Rc у издателя создали бы владение «в обратную
//     сторону»: подписчик, держащий Rc на издателя, образовал бы цикл Rc и
//     утечку.
//   - Сравнение подписчиков: Rc<dyn Trait> — «жирный» указатель (данные +
//     vtable). Сравнивать его целиком ненадёжно (vtable могут различаться у
//     одного объекта), поэтому сравниваем только адрес данных: addr_eq.
//   - Реентерабельность — главная ловушка: если вызывать notify под
//     `borrow()` на RefCell, то подписчик, который в ответ зовёт subscribe
//     (borrow_mut), получит panic BorrowMutError. Решение: под borrow_mut
//     чистим мёртвых и копируем живых в локальный Vec<Rc<..>>, отпускаем
//     borrow и только потом вызываем notify по снимку. Побочный эффект —
//     снимок задаёт семантику «кто успел подписаться до начала рассылки».
//   - Снимок держит сильные Rc на время рассылки: подписчик не умрёт посреди
//     publish, даже если его отписали.
//   - В многопоточной версии: Arc + Weak, Mutex вместо RefCell, и снова —
//     нельзя держать блокировку во время вызова чужого кода (deadlock).
//
// Что обычно спрашивают дальше:
//   - Каналы вместо наблюдателей (mpsc/broadcast), подписки с RAII-токеном
//     (drop отписывает), утечки через Rc-циклы и как их находить.
// ============================================================================

pub trait Observer<E> {
    fn notify(&self, event: &E);
}

pub struct Subject<E> {
    observers: RefCell<Vec<Weak<dyn Observer<E>>>>,
}

fn same<E>(weak: &Weak<dyn Observer<E>>, rc: &Rc<dyn Observer<E>>) -> bool {
    std::ptr::addr_eq(weak.as_ptr(), Rc::as_ptr(rc))
}

impl<E> Subject<E> {
    pub fn new() -> Self {
        Subject {
            observers: RefCell::new(Vec::new()),
        }
    }

    pub fn subscribe(&self, observer: &Rc<dyn Observer<E>>) -> bool {
        let mut list = self.observers.borrow_mut();
        list.retain(|w| w.strong_count() > 0);
        if list.iter().any(|w| same(w, observer)) {
            return false;
        }
        list.push(Rc::downgrade(observer));
        true
    }

    pub fn unsubscribe(&self, observer: &Rc<dyn Observer<E>>) -> bool {
        let mut list = self.observers.borrow_mut();
        let before = list.len();
        list.retain(|w| w.strong_count() > 0 && !same(w, observer));
        list.len() != before
    }

    pub fn publish(&self, event: &E) -> usize {
        let snapshot: Vec<Rc<dyn Observer<E>>> = {
            let mut list = self.observers.borrow_mut();
            list.retain(|w| w.strong_count() > 0);
            list.iter().filter_map(Weak::upgrade).collect()
        };
        for observer in &snapshot {
            observer.notify(event);
        }
        snapshot.len()
    }

    pub fn subscriber_count(&self) -> usize {
        self.observers
            .borrow()
            .iter()
            .filter(|w| w.strong_count() > 0)
            .count()
    }
}

pub struct FnObserver<E> {
    f: Box<dyn Fn(&E)>,
}

impl<E: 'static> FnObserver<E> {
    pub fn new(f: impl Fn(&E) + 'static) -> Rc<FnObserver<E>> {
        Rc::new(FnObserver { f: Box::new(f) })
    }
}

impl<E> Observer<E> for FnObserver<E> {
    fn notify(&self, event: &E) {
        (self.f)(event);
    }
}
