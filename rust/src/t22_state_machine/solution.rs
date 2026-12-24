// ============================================================================
// РЕШЕНИЕ задачи 22. Не подглядывай, пока не попробуешь сам :)
// ============================================================================
//
// Вопросы интервьюеру: таймауты и автоматические переходы, откат, аудит,
// параллельные события, сохранение в БД.
//
// Разбор.
//   - Состояние — enum с данными: у Paid есть сумма, у Shipped — трек-номер, а
//     у Created ничего нет. С флагами (paid: bool, tracking: Option<String>)
//     возможны невозможные комбинации («отгружен, но не оплачен»).
//   - Переход — один match по паре (состояние, событие). Я не использую `_ =>`
//     в match по СОСТОЯНИЮ для имён, поэтому при добавлении нового варианта
//     компилятор укажет на все места, которые надо обновить. Общую «ловушку»
//     для недопустимых пар оставляем единственной, в самом конце.
//   - Порядок проверок: сначала допустимость пары, потом значения (Pay(0) из
//     Shipped — это Invalid, а не InvalidAmount: событие вообще не уместно).
//   - apply чистая функция (&self -> новое состояние): легко тестировать и
//     повторно использовать для «а что если». Order хранит историю и не
//     меняет состояние при ошибке: сначала вычисляем новое, затем подменяем
//     (mem::replace), чтобы не клонировать.
//   - allowed_events выводится из того же match логики; чтобы не рассинхронизировать,
//     тест проверяет согласованность с apply.
//
// Что обычно спрашивают дальше:
//   - Typestate-паттерн (каждое состояние — свой тип, недопустимый переход не
//     компилируется), иерархические автоматы, event sourcing.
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
    fn name(&self) -> &'static str {
        match self {
            State::Created => "created",
            State::Paid { .. } => "paid",
            State::Shipped { .. } => "shipped",
            State::Delivered => "delivered",
            State::Cancelled { .. } => "cancelled",
            State::Refunded => "refunded",
        }
    }

    pub fn apply(&self, event: &Event) -> Result<State, TransitionError> {
        match (self, event) {
            (State::Created, Event::Pay(a)) => {
                if *a == 0 {
                    Err(TransitionError::InvalidAmount)
                } else {
                    Ok(State::Paid { amount: *a })
                }
            }
            (State::Created, Event::Cancel(r)) | (State::Paid { .. }, Event::Cancel(r)) => {
                Ok(State::Cancelled { reason: r.clone() })
            }
            (State::Paid { .. }, Event::Ship(t)) => {
                if t.trim().is_empty() {
                    Err(TransitionError::EmptyTracking)
                } else {
                    Ok(State::Shipped {
                        tracking: t.clone(),
                    })
                }
            }
            (State::Paid { .. }, Event::Refund) | (State::Delivered, Event::Refund) => {
                Ok(State::Refunded)
            }
            (State::Shipped { .. }, Event::Deliver) => Ok(State::Delivered),
            _ => Err(TransitionError::Invalid {
                state: self.name(),
                event: event_name(event),
            }),
        }
    }

    pub fn is_terminal(&self) -> bool {
        matches!(self, State::Cancelled { .. } | State::Refunded)
    }

    pub fn allowed_events(&self) -> Vec<&'static str> {
        match self {
            State::Created => vec!["pay", "cancel"],
            State::Paid { .. } => vec!["ship", "cancel", "refund"],
            State::Shipped { .. } => vec!["deliver"],
            State::Delivered => vec!["refund"],
            State::Cancelled { .. } | State::Refunded => vec![],
        }
    }
}

fn event_name(event: &Event) -> &'static str {
    match event {
        Event::Pay(_) => "pay",
        Event::Ship(_) => "ship",
        Event::Deliver => "deliver",
        Event::Cancel(_) => "cancel",
        Event::Refund => "refund",
    }
}

pub struct Order {
    state: State,
    history: Vec<State>,
}

impl Order {
    pub fn new() -> Self {
        Order {
            state: State::Created,
            history: Vec::new(),
        }
    }

    pub fn handle(&mut self, event: Event) -> Result<(), TransitionError> {
        let next = self.state.apply(&event)?;
        let previous = std::mem::replace(&mut self.state, next);
        self.history.push(previous);
        Ok(())
    }

    pub fn state(&self) -> &State {
        &self.state
    }

    pub fn history(&self) -> &[State] {
        &self.history
    }
}
