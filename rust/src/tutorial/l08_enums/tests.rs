use super::*;

fn close(a: f64, b: f64) -> bool {
    (a - b).abs() < 1e-9
}

#[test]
fn shape_areas() {
    assert!(close(Shape::Circle { r: 1.0 }.area(), std::f64::consts::PI));
    assert!(close(Shape::Rect { w: 2.0, h: 3.5 }.area(), 7.0));
    assert!(close(Shape::Triangle(3.0, 4.0, 5.0).area(), 6.0));
    assert!(close(Shape::Circle { r: 0.0 }.area(), 0.0));
}

#[test]
fn weekend() {
    assert!(Weekday::Sat.is_weekend());
    assert!(Weekday::Sun.is_weekend());
    assert!(!Weekday::Fri.is_weekend());
    assert!(!Weekday::Mon.is_weekend());
}

#[test]
fn weekday_next_cycles() {
    assert_eq!(Weekday::Mon.next(), Weekday::Tue);
    assert_eq!(Weekday::Sat.next(), Weekday::Sun);
    assert_eq!(Weekday::Sun.next(), Weekday::Mon);
    let mut d = Weekday::Wed;
    for _ in 0..7 {
        d = d.next();
    }
    assert_eq!(d, Weekday::Wed);
}

#[test]
fn weekday_from_number() {
    assert_eq!(Weekday::from_number(1), Some(Weekday::Mon));
    assert_eq!(Weekday::from_number(7), Some(Weekday::Sun));
    assert_eq!(Weekday::from_number(0), None);
    assert_eq!(Weekday::from_number(8), None);
}

#[test]
fn parse_cmd_valid() {
    assert_eq!(parse_cmd("push 5"), Some(Cmd::Push(5)));
    assert_eq!(parse_cmd("  PUSH   -12 "), Some(Cmd::Push(-12)));
    assert_eq!(parse_cmd("pop"), Some(Cmd::Pop));
    assert_eq!(parse_cmd("Add"), Some(Cmd::Add));
    assert_eq!(parse_cmd("clear"), Some(Cmd::Clear));
}

#[test]
fn parse_cmd_invalid() {
    assert_eq!(parse_cmd(""), None);
    assert_eq!(parse_cmd("push"), None);
    assert_eq!(parse_cmd("push x"), None);
    assert_eq!(parse_cmd("push 1 2"), None);
    assert_eq!(parse_cmd("pop 1"), None);
    assert_eq!(parse_cmd("jump"), None);
}

#[test]
fn run_basic() {
    let cmds = [Cmd::Push(1), Cmd::Push(2), Cmd::Add, Cmd::Push(10)];
    assert_eq!(run(&cmds), [3, 10]);
}

#[test]
fn run_ignores_invalid_ops() {
    assert_eq!(run(&[Cmd::Pop, Cmd::Add]), Vec::<i32>::new());
    assert_eq!(run(&[Cmd::Push(1), Cmd::Add]), [1]);
    assert_eq!(
        run(&[Cmd::Push(1), Cmd::Push(2), Cmd::Clear]),
        Vec::<i32>::new()
    );
    assert_eq!(run(&[Cmd::Push(5), Cmd::Pop, Cmd::Pop]), Vec::<i32>::new());
}

#[test]
fn first_even_square_cases() {
    assert_eq!(first_even_square(&[1, 3, 4, 6]), Some(16));
    assert_eq!(first_even_square(&[1, 3]), None);
    assert_eq!(first_even_square(&[]), None);
    assert_eq!(first_even_square(&[-2]), Some(4));
}

#[test]
fn parse_or_default_cases() {
    assert_eq!(parse_or_default("42", 0), 42);
    assert_eq!(parse_or_default("  -7 ", 0), -7);
    assert_eq!(parse_or_default("abc", 9), 9);
    assert_eq!(parse_or_default("", 3), 3);
}
