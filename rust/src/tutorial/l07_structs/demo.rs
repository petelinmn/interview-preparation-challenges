//! Примеры к уроку 7. Запуск: `cargo test l07_structs::demo -- --nocapture`

#[derive(Debug, Clone, PartialEq, Default)]
struct Config {
    host: String,
    port: u16,
    verbose: bool,
}

impl Config {
    fn new(host: &str) -> Self {
        Self {
            host: host.to_string(),
            port: 80,
            verbose: false,
        }
    }
    fn with_port(mut self, port: u16) -> Self {
        self.port = port;
        self
    }
    fn url(&self) -> String {
        format!("{}:{}", self.host, self.port)
    }
    fn set_verbose(&mut self, on: bool) {
        self.verbose = on;
    }
    fn into_host(self) -> String {
        self.host
    }
}

#[test]
fn demo_struct_and_methods() {
    let mut c = Config::new("localhost").with_port(8080);
    c.set_verbose(true);
    assert_eq!(c.url(), "localhost:8080");
    assert!(c.verbose);
    let host = c.into_host(); // c потреблена
    assert_eq!(host, "localhost");
}

#[test]
fn demo_update_syntax_and_default() {
    let base = Config::new("a");
    let other = Config {
        port: 9,
        ..base.clone()
    };
    assert_eq!((other.host.as_str(), other.port), ("a", 9));
    let d = Config::default(); // нули и пустые строки
    assert_eq!((d.host.as_str(), d.port, d.verbose), ("", 0, false));
}

#[test]
fn demo_tuple_struct_newtype() {
    #[derive(Debug, Clone, Copy, PartialEq, PartialOrd)]
    struct Meters(f64);
    let a = Meters(1.5);
    let b = Meters(2.0);
    assert!(a < b); // derive(PartialOrd)
    assert_eq!(a.0 + b.0, 3.5);
}

#[test]
fn demo_derive_ord_and_hash() {
    use std::collections::HashSet;
    #[derive(Debug, PartialEq, Eq, Hash, PartialOrd, Ord, Clone)]
    struct Version {
        major: u32,
        minor: u32,
    }
    let a = Version { major: 1, minor: 9 };
    let b = Version { major: 2, minor: 0 };
    assert!(a < b); // поля сравниваются по порядку объявления
    let set: HashSet<Version> = [a.clone(), a, b].into_iter().collect();
    assert_eq!(set.len(), 2);
}

#[test]
fn demo_destructuring() {
    struct P {
        x: i32,
        y: i32,
    }
    let p = P { x: 3, y: -3 };
    let P { x, y } = p;
    assert_eq!(x + y, 0);
}
