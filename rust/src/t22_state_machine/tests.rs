use super::*;

fn all_events() -> Vec<Event> {
    vec![
        Event::Pay(10),
        Event::Ship("TRK1".into()),
        Event::Deliver,
        Event::Cancel("changed my mind".into()),
        Event::Refund,
    ]
}

fn name_of(e: &Event) -> &'static str {
    match e {
        Event::Pay(_) => "pay",
        Event::Ship(_) => "ship",
        Event::Deliver => "deliver",
        Event::Cancel(_) => "cancel",
        Event::Refund => "refund",
    }
}

#[test]
fn happy_path() {
    let mut o = Order::new();
    assert_eq!(o.state(), &State::Created);
    o.handle(Event::Pay(100)).unwrap();
    assert_eq!(o.state(), &State::Paid { amount: 100 });
    o.handle(Event::Ship("TRK9".into())).unwrap();
    assert_eq!(
        o.state(),
        &State::Shipped {
            tracking: "TRK9".into()
        }
    );
    o.handle(Event::Deliver).unwrap();
    assert_eq!(o.state(), &State::Delivered);
    o.handle(Event::Refund).unwrap();
    assert_eq!(o.state(), &State::Refunded);
    assert!(o.state().is_terminal());
    assert_eq!(o.history().len(), 4);
    assert_eq!(o.history()[0], State::Created);
    assert_eq!(o.history()[3], State::Delivered);
}

#[test]
fn cancel_and_refund_branches() {
    let mut o = Order::new();
    o.handle(Event::Cancel("oops".into())).unwrap();
    assert_eq!(
        o.state(),
        &State::Cancelled {
            reason: "oops".into()
        }
    );
    assert!(o.state().is_terminal());

    let mut o = Order::new();
    o.handle(Event::Pay(5)).unwrap();
    o.handle(Event::Refund).unwrap();
    assert_eq!(o.state(), &State::Refunded);
}

#[test]
fn invalid_pairs_report_names() {
    let mut o = Order::new();
    assert_eq!(
        o.handle(Event::Ship("T".into())),
        Err(TransitionError::Invalid {
            state: "created",
            event: "ship"
        })
    );
    o.handle(Event::Pay(1)).unwrap();
    assert_eq!(
        o.handle(Event::Pay(1)),
        Err(TransitionError::Invalid {
            state: "paid",
            event: "pay"
        })
    );
    assert_eq!(
        o.handle(Event::Deliver),
        Err(TransitionError::Invalid {
            state: "paid",
            event: "deliver"
        })
    );
}

#[test]
fn field_validation_comes_after_pair_validation() {
    let mut o = Order::new();
    assert_eq!(o.handle(Event::Pay(0)), Err(TransitionError::InvalidAmount));
    o.handle(Event::Pay(3)).unwrap();
    assert_eq!(
        o.handle(Event::Ship("   ".into())),
        Err(TransitionError::EmptyTracking)
    );
    o.handle(Event::Ship("OK".into())).unwrap();
    // Pay(0) в состоянии Shipped — недопустимая пара, а не «плохая сумма»
    assert_eq!(
        o.handle(Event::Pay(0)),
        Err(TransitionError::Invalid {
            state: "shipped",
            event: "pay"
        })
    );
}

#[test]
fn failed_events_do_not_change_state_or_history() {
    let mut o = Order::new();
    o.handle(Event::Pay(7)).unwrap();
    let before = o.state().clone();
    assert!(o.handle(Event::Deliver).is_err());
    assert!(o.handle(Event::Ship("".into())).is_err());
    assert_eq!(o.state(), &before);
    assert_eq!(o.history(), &[State::Created]);
}

#[test]
fn terminal_states_accept_nothing() {
    for terminal in [State::Refunded, State::Cancelled { reason: "x".into() }] {
        assert!(terminal.is_terminal());
        assert!(terminal.allowed_events().is_empty());
        for e in all_events() {
            assert!(terminal.apply(&e).is_err());
        }
    }
    assert!(!State::Created.is_terminal());
    assert!(!State::Delivered.is_terminal());
}

#[test]
fn allowed_events_agree_with_apply() {
    let states = [
        State::Created,
        State::Paid { amount: 1 },
        State::Shipped {
            tracking: "T".into(),
        },
        State::Delivered,
        State::Cancelled { reason: "r".into() },
        State::Refunded,
    ];
    for s in &states {
        let allowed = s.allowed_events();
        for e in all_events() {
            let ok = s.apply(&e).is_ok();
            assert_eq!(
                ok,
                allowed.contains(&name_of(&e)),
                "state {s:?}, event {e:?}, allowed {allowed:?}"
            );
        }
    }
    assert_eq!(
        State::Paid { amount: 1 }.allowed_events(),
        ["ship", "cancel", "refund"]
    );
}

#[test]
fn apply_is_pure() {
    let s = State::Created;
    let a = s.apply(&Event::Pay(5)).unwrap();
    let b = s.apply(&Event::Pay(5)).unwrap();
    assert_eq!(a, b);
    assert_eq!(s, State::Created);
}
