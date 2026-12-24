// ============================================================================
// Задача 22: конечный автомат заказа на enum
// ============================================================================
//
// Контекст. Заказ проходит через строго определённые состояния. Недопустимый
// переход (отгрузить неоплаченный заказ) должен быть невозможен — и это
// проверяется компилятором (исчерпывающий match), а не флагами и if-ами.
//
// Состояния State: Created, Paid { amount: u32 }, Shipped { tracking: String },
// Delivered, Cancelled { reason: String }, Refunded.
// События Event: Pay(u32), Ship(String), Deliver, Cancel(String), Refund.
//
// Допустимые переходы:
//   Created   + Pay(a), a > 0       -> Paid { amount: a }
//   Created   + Cancel(reason)      -> Cancelled { reason }
//   Paid      + Ship(t), t не пуст  -> Shipped { tracking: t }
//   Paid      + Cancel(reason)      -> Cancelled { reason }
//   Paid      + Refund              -> Refunded
//   Shipped   + Deliver             -> Delivered
//   Delivered + Refund              -> Refunded
// Всё остальное — ошибка.
//
// Требования:
//   1. State::apply(&self, event: &Event) -> Result<State, TransitionError>.
//      Ошибки: TransitionError::InvalidAmount (Pay(0)), EmptyTracking
//      (Ship("") или из пробелов), Invalid { state: &'static str,
//      event: &'static str } для остальных недопустимых пар; имена —
//      "created" / "paid" / "shipped" / "delivered" / "cancelled" / "refunded"
//      и "pay" / "ship" / "deliver" / "cancel" / "refund". Сначала проверяется
//      допустимость пары (состояние, событие), затем значения полей.
//   2. State::is_terminal() — Cancelled и Refunded.
//   3. State::allowed_events() -> Vec<&'static str> — имена событий,
//      допустимых из этого состояния, в порядке pay, ship, deliver, cancel,
//      refund.
//   4. Order: new() (состояние Created, пустая история); handle(&mut self,
//      event: Event) -> Result<(), TransitionError> — при ошибке состояние
//      НЕ меняется; state(&self) -> &State; history(&self) -> &[State] — все
//      состояния, в которых заказ БЫЛ, не считая текущего, по порядку.
//
// Подумай, прежде чем писать:
//   - Какие вопросы задать интервьюеру? (Нужны ли таймауты? Откат? События
//     внешние или внутренние? Сохранять ли аудит?)
//   - Чем enum с данными лучше набора bool-флагов?
//   - Почему apply берёт &Event и &self, а не потребляет их? Когда лучше self?
//   - Как не забыть обработать новое состояние при добавлении в enum?
//     (match без `_ =>` — компилятор подскажет.)
//
// Проверка:  cargo test t22_state_machine
//            cargo test --features solution t22_state_machine   (против решения)
//
// Подсказки, если застрянешь (читай по одной):
//   1. match (self, event) { (State::Created, Event::Pay(a)) => ..., _ => Err(...) }
//   2. Имена состояний/событий вынеси в маленькие методы name().
// ============================================================================

#[derive(Debug, Clone, PartialEq, Eq)]
pub enum State {
    Created,
    Paid { amount: u32 },
    Shipped { tracking: String },
    Delivered,
    Cancelled { reason: String },
    Refunded,
}

#[derive(Debug, Clone, PartialEq, Eq)]
pub enum Event {
    Pay(u32),
    Ship(String),
    Deliver,
    Cancel(String),
    Refund,
}

#[derive(Debug, PartialEq, Eq)]
pub enum TransitionError {
    InvalidAmount,
    EmptyTracking,
    Invalid {
        state: &'static str,
        event: &'static str,
    },
}

impl State {
    pub fn apply(&self, _event: &Event) -> Result<State, TransitionError> {
        todo!()
    }

    pub fn is_terminal(&self) -> bool {
        todo!()
    }

    pub fn allowed_events(&self) -> Vec<&'static str> {
        todo!()
    }
}

pub struct Order {
    // TODO: поля
}

impl Order {
    pub fn new() -> Self {
        todo!()
    }

    pub fn handle(&mut self, _event: Event) -> Result<(), TransitionError> {
        todo!()
    }

    pub fn state(&self) -> &State {
        todo!()
    }

    pub fn history(&self) -> &[State] {
        todo!()
    }
}
