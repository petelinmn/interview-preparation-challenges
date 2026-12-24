use std::cell::RefCell;
use std::rc::{Rc, Weak};

// ============================================================================
// Задача 35: паттерн «наблюдатель» на Weak и трейт-объектах
// ============================================================================
//
// Контекст. Издатель (Subject) уведомляет подписчиков о событиях. Издатель НЕ
// должен продлевать жизнь подписчикам: если подписчик уничтожен, он молча
// исчезает из рассылки (никаких утечек и циклов Rc).
//
// Требования:
//   1. trait Observer<E> { fn notify(&self, event: &E); } — метод принимает &self
//      (изменяемое состояние подписчика — через RefCell/Cell внутри).
//   2. Subject<E>::new(). subscribe(&self, observer: &Rc<dyn Observer<E>>)
//      — запоминает Weak (не Rc!). Повторная подписка того же объекта (по
//      указателю) игнорируется и возвращает false; новая — true.
//   3. unsubscribe(&self, observer: &Rc<dyn Observer<E>>) -> bool.
//   4. publish(&self, event: &E) -> usize: уведомляет живых подписчиков В ПОРЯДКЕ
//      подписки, возвращает число доставленных. Умершие (Weak не обновился)
//      удаляются из списка.
//   5. subscriber_count(&self) -> usize — число ЖИВЫХ подписчиков.
//   6. Реентерабельность: подписчик в notify может вызывать subscribe/
//      unsubscribe/publish того же Subject. Это не должно паниковать (BorrowMutError):
//      нельзя удерживать borrow RefCell во время вызова notify. Подписчик,
//      добавленный во время рассылки, получит только СЛЕДУЮЩИЕ события;
//      подписчик, отписанный во время рассылки, текущее событие, если ещё не
//      получил, всё равно получит (рассылка идёт по снимку списка).
//   7. FnObserver<E>::new(f: impl Fn(&E) + 'static) -> Rc<FnObserver<E>> —
//      обёртка-наблюдатель из замыкания (удобно в тестах).
//
// Подумай, прежде чем писать:
//   - Какие вопросы задать интервьюеру? (Потоки — Arc/Mutex? Порядок
//     доставки? Что при панике подписчика? Нужны ли приоритеты?)
//   - Почему Weak, а не Rc: что произойдёт с Rc-подписчиками и их циклами?
//   - Как сравнивать подписчиков (Rc::ptr_eq на dyn: сравнивай адреса данных
//     через Rc::as_ptr и std::ptr::addr_eq)?
//   - Почему снимок (Vec<Rc<..>>) безопасен для реентерабельности?
//
// Проверка:  cargo test t35_observer
//            cargo test --features solution t35_observer   (против решения)
//
// Подсказки, если застрянешь (читай по одной):
//   1. RefCell<Vec<Weak<dyn Observer<E>>>> внутри Subject.
//   2. В publish: сначала под borrow_mut почисти мёртвых и клонируй живых Rc
//      в локальный Vec, отпусти borrow, затем вызывай notify.
// ============================================================================

pub trait Observer<E> {
    fn notify(&self, event: &E);
}

pub struct Subject<E> {
    // TODO: поля
    _observers: RefCell<Vec<Weak<dyn Observer<E>>>>,
}

impl<E> Subject<E> {
    pub fn new() -> Self {
        todo!()
    }

    pub fn subscribe(&self, _observer: &Rc<dyn Observer<E>>) -> bool {
        todo!()
    }

    pub fn unsubscribe(&self, _observer: &Rc<dyn Observer<E>>) -> bool {
        todo!()
    }

    pub fn publish(&self, _event: &E) -> usize {
        todo!()
    }

    pub fn subscriber_count(&self) -> usize {
        todo!()
    }
}

pub struct FnObserver<E> {
    // TODO: поля
    _f: Box<dyn Fn(&E)>,
}

impl<E: 'static> FnObserver<E> {
    pub fn new(_f: impl Fn(&E) + 'static) -> Rc<FnObserver<E>> {
        todo!()
    }
}

impl<E> Observer<E> for FnObserver<E> {
    fn notify(&self, _event: &E) {
        todo!()
    }
}
