//! Примеры к уроку 9. Запуск: `cargo test l09_errors::demo -- --nocapture`
use std::error::Error;
use std::fmt;
use std::num::ParseIntError;

#[derive(Debug)]
enum ConfigError {
    Missing(&'static str),
    Parse(ParseIntError),
}

impl fmt::Display for ConfigError {
    fn fmt(&self, f: &mut fmt::Formatter) -> fmt::Result {
        match self {
            ConfigError::Missing(key) => write!(f, "нет ключа {key}"),
            ConfigError::Parse(e) => write!(f, "не число: {e}"),
        }
    }
}

impl Error for ConfigError {
    fn source(&self) -> Option<&(dyn Error + 'static)> {
        match self {
            ConfigError::Parse(e) => Some(e), // цепочка причин, как InnerException
            ConfigError::Missing(_) => None,
        }
    }
}

impl From<ParseIntError> for ConfigError {
    fn from(e: ParseIntError) -> Self {
        ConfigError::Parse(e)
    }
}

fn port(text: Option<&str>) -> Result<u16, ConfigError> {
    let text = text.ok_or(ConfigError::Missing("port"))?; // Option → Result
    let n = text.trim().parse::<u16>()?; // ParseIntError → ConfigError (From)
    Ok(n)
}

#[test]
fn demo_question_mark_and_from() {
    assert_eq!(port(Some(" 8080 ")).unwrap(), 8080);
    assert!(matches!(port(None), Err(ConfigError::Missing("port"))));
    let err = port(Some("abc")).unwrap_err();
    assert!(err.to_string().starts_with("не число"));
    assert!(err.source().is_some());
}

#[test]
fn demo_box_dyn_error() {
    fn run(a: &str, b: &str) -> Result<i32, Box<dyn Error>> {
        let x: i32 = a.parse()?; // ParseIntError → Box<dyn Error>
        let y: i32 = b.parse()?;
        if y == 0 {
            return Err("деление на ноль".into()); // &str → Box<dyn Error>
        }
        Ok(x / y)
    }
    assert_eq!(run("10", "2").unwrap(), 5);
    assert_eq!(run("1", "0").unwrap_err().to_string(), "деление на ноль");
    assert!(run("x", "1").is_err());
}

#[test]
fn demo_combinators() {
    let ok: Result<i32, String> = Ok(2);
    let bad: Result<i32, String> = Err("boom".into());
    assert_eq!(ok.clone().map(|x| x + 1), Ok(3));
    assert_eq!(bad.clone().unwrap_or(0), 0);
    assert_eq!(bad.clone().map_err(|e| e.len()), Err(4));
    assert_eq!(ok.clone().ok(), Some(2));
    assert_eq!(bad.unwrap_or_else(|e| e.len() as i32), 4);
    assert_eq!(Some(1).ok_or("пусто"), Ok(1));
}

#[test]
fn demo_collect_results() {
    let good: Result<Vec<i32>, _> = "1 2 3".split(' ').map(str::parse::<i32>).collect();
    assert_eq!(good.unwrap(), [1, 2, 3]);
    let bad: Result<Vec<i32>, _> = "1 x 3".split(' ').map(str::parse::<i32>).collect();
    assert!(bad.is_err()); // остановились на первой ошибке

    // Итератор Result можно ещё и разделить
    let (oks, errs): (Vec<_>, Vec<_>) = "1 x 3"
        .split(' ')
        .map(str::parse::<i32>)
        .partition(|r| r.is_ok());
    assert_eq!((oks.len(), errs.len()), (2, 1));
}

#[test]
#[should_panic(expected = "не должно случиться")]
fn demo_expect_panics() {
    let r: Result<i32, String> = Err("x".into());
    r.expect("не должно случиться");
}
