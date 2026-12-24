//! Примеры к уроку 12. Запуск: `cargo test l12_lifetimes::demo -- --nocapture`

fn longest<'a>(a: &'a str, b: &'a str) -> &'a str {
    if a.len() >= b.len() { a } else { b }
}

fn first_of<'a, 'b>(a: &'a str, _b: &'b str) -> &'a str {
    a // результат зависит только от a
}

struct Holder<'a> {
    part: &'a str,
}

impl<'a> Holder<'a> {
    fn new(text: &'a str) -> Self {
        Holder {
            part: text.split(',').next().unwrap_or(""),
        }
    }
    // результат привязан к 'a (к исходному тексту), а не к &self
    fn part(&self) -> &'a str {
        self.part
    }
}

#[test]
fn demo_longest_with_one_lifetime() {
    let a = String::from("abcd");
    let result;
    {
        let b = String::from("xy");
        result = longest(&a, &b); // оба живы здесь
        assert_eq!(result, "abcd");
    }
    // Использовать result за пределами блока нельзя: longest связывает его и с b.
}

#[test]
fn demo_two_lifetimes() {
    let a = String::from("long-lived");
    let result;
    {
        let b = String::from("short");
        result = first_of(&a, &b);
    } // b уничтожена, а result привязан только к a
    assert_eq!(result, "long-lived");
}

#[test]
fn demo_struct_with_reference() {
    let text = String::from("alpha,beta");
    let part;
    {
        let h = Holder::new(&text);
        part = h.part(); // &'a str переживает сам Holder
    }
    assert_eq!(part, "alpha");
}

#[test]
fn demo_static() {
    let s: &'static str = "литерал живёт всю программу";
    fn name(code: u8) -> &'static str {
        match code {
            0 => "zero",
            _ => "other",
        }
    }
    assert!(!s.is_empty());
    assert_eq!(name(0), "zero");

    // Для потоков нужен 'static или владение: данные перемещаются внутрь
    let owned = String::from("move me");
    let handle = std::thread::spawn(move || owned.len());
    assert_eq!(handle.join().unwrap(), 7);
}

#[test]
fn demo_when_to_own_instead() {
    // Вместо хранения ссылок проще хранить владельца, если время жизни мешает.
    struct Owned {
        name: String,
    }
    fn make(name: &str) -> Owned {
        Owned {
            name: name.to_string(), // копия: никаких 'a
        }
    }
    assert_eq!(make("x").name, "x");
}
