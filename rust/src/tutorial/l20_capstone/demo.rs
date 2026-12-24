//! Примеры к уроку 20. Запуск: `cargo test l20_capstone::demo -- --nocapture`
//!
//! Мини-пример «слайсовых шаблонов», на которых строится разбор команд в упражнении.

fn route(line: &str) -> String {
    let words: Vec<&str> = line.split_whitespace().collect();
    match words.as_slice() {
        ["ping"] => "pong".to_string(),
        ["echo", rest @ ..] => rest.join(" "),
        ["add", a, b] => match (a.parse::<i32>(), b.parse::<i32>()) {
            (Ok(a), Ok(b)) => (a + b).to_string(),
            _ => "bad args".to_string(),
        },
        [cmd @ "add", ..] => format!("bad args for {cmd}"),
        [cmd, ..] => format!("unknown {cmd}"),
        [] => "empty".to_string(),
    }
}

#[test]
fn demo_slice_patterns() {
    assert_eq!(route("ping"), "pong");
    assert_eq!(route("echo a b c"), "a b c");
    assert_eq!(route("echo"), "");
    assert_eq!(route("add 2 3"), "5");
    assert_eq!(route("add 2 x"), "bad args");
    assert_eq!(route("add 1"), "bad args for add");
    assert_eq!(route("jump"), "unknown jump");
    assert_eq!(route("   "), "empty");
}
