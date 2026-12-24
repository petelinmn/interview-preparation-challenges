//! Примеры к уроку 8. Запуск: `cargo test l08_enums::demo -- --nocapture`

#[derive(Debug, PartialEq)]
enum Msg {
    Quit,
    Move { x: i32, y: i32 },
    Write(String),
}

fn describe(m: &Msg) -> String {
    match m {
        Msg::Quit => "quit".to_string(),
        Msg::Move { x: 0, y } => format!("вертикально на {y}"),
        Msg::Move { x, y } => format!("на ({x}, {y})"),
        Msg::Write(s) if s.is_empty() => "пусто".to_string(),
        Msg::Write(s) => format!("текст {s}"),
    }
}

#[test]
fn demo_enum_with_data() {
    assert_eq!(describe(&Msg::Quit), "quit");
    assert_eq!(describe(&Msg::Move { x: 0, y: 5 }), "вертикально на 5");
    assert_eq!(describe(&Msg::Move { x: 1, y: 2 }), "на (1, 2)");
    assert_eq!(describe(&Msg::Write(String::new())), "пусто");
    assert_eq!(describe(&Msg::Write("hi".into())), "текст hi");
}

#[test]
fn demo_option_combinators() {
    let some = Some(4);
    let none: Option<i32> = None;
    assert_eq!(some.map(|x| x * 2), Some(8));
    assert_eq!(none.map(|x| x * 2), None);
    assert_eq!(none.unwrap_or(7), 7);
    assert_eq!(
        some.and_then(|x| if x > 3 { Some(x) } else { None }),
        Some(4)
    );
    assert_eq!(some.filter(|x| x % 2 == 1), None);
    assert!(some.is_some_and(|x| x > 3));
    assert_eq!(Some(3).or(Some(9)), Some(3));
    assert_eq!(None.or(Some(9)), Some(9));
}

#[test]
fn demo_if_let_and_let_else() {
    let v = vec![1, 2, 3];
    if let Some(first) = v.first() {
        assert_eq!(*first, 1);
    }

    fn parse_port(s: &str) -> Option<u16> {
        let Some((_, port)) = s.split_once(':') else {
            return None; // let-else: ранний выход
        };
        port.parse().ok()
    }
    assert_eq!(parse_port("host:80"), Some(80));
    assert_eq!(parse_port("host"), None);
    assert_eq!(parse_port("host:x"), None);
}

#[test]
fn demo_matches_and_while_let() {
    #[derive(Debug, Clone, Copy)]
    enum Day {
        Sat,
        Sun,
        Mon,
    }
    assert!(matches!(Day::Sat, Day::Sat | Day::Sun));
    assert!(matches!(Day::Sun, Day::Sat | Day::Sun));
    assert!(!matches!(Day::Mon, Day::Sat | Day::Sun));

    let mut stack = vec![1, 2, 3];
    let mut popped = Vec::new();
    while let Some(top) = stack.pop() {
        popped.push(top);
    }
    assert_eq!(popped, [3, 2, 1]);
}

#[test]
fn demo_option_question_mark() {
    fn sum_first_two(v: &[i32]) -> Option<i32> {
        let a = v.first()?; // None → сразу вернуть None
        let b = v.get(1)?;
        Some(a + b)
    }
    assert_eq!(sum_first_two(&[1, 2, 3]), Some(3));
    assert_eq!(sum_first_two(&[1]), None);
}

#[test]
fn demo_enum_as_number() {
    #[derive(Clone, Copy)]
    enum Level {
        Low = 1,
        High = 10,
    }
    assert_eq!(Level::Low as i32 + Level::High as i32, 11);
}
