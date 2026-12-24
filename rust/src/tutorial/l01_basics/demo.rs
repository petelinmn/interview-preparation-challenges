//! Примеры к уроку 1. Запуск: `cargo test l01_basics::demo -- --nocapture`

#[test]
fn demo_shadowing_and_mut() {
    let x = 5;
    let x = x * 2; // затенение: новая переменная
    let mut y = x;
    y += 1;
    println!("x = {x}, y = {y}");
    assert_eq!((x, y), (10, 11));

    let spaces = "   ";
    let spaces = spaces.len(); // тип сменился: &str -> usize
    assert_eq!(spaces, 3);
}

#[test]
fn demo_expressions() {
    let n = 7;
    let kind = if n % 2 == 0 {
        "чётное"
    } else {
        "нечётное"
    };
    let squared = {
        let t = n * n;
        t + 1 // нет `;` — это значение блока
    };
    println!("{n}: {kind}, {squared}");
    assert_eq!(kind, "нечётное");
    assert_eq!(squared, 50);
}

#[test]
fn demo_match() {
    fn describe(n: i32) -> &'static str {
        match n {
            i32::MIN..=-1 => "отрицательное",
            0 => "ноль",
            1 | 2 | 3 => "маленькое",
            x if x % 2 == 0 => "большое чётное",
            _ => "большое нечётное",
        }
    }
    assert_eq!(describe(-5), "отрицательное");
    assert_eq!(describe(2), "маленькое");
    assert_eq!(describe(10), "большое чётное");
    assert_eq!(describe(11), "большое нечётное");

    // match по кортежу
    let t = match (3 % 3, 3 % 5) {
        (0, 0) => "оба",
        (0, _) => "первое",
        _ => "другое",
    };
    assert_eq!(t, "первое");
}

#[test]
fn demo_numbers() {
    let big: i64 = 3_000_000_000;
    assert!(i32::try_from(big).is_err()); // не влезает
    assert_eq!(i64::from(7_i32), 7);
    assert_eq!(300_i32 as u8, 44); // `as` молча усекает: 300 mod 256

    assert_eq!(i32::MAX.checked_add(1), None); // переполнение как Option
    assert_eq!(i32::MAX.wrapping_add(1), i32::MIN);
    assert_eq!(250_u8.saturating_add(10), 255);

    assert_eq!("42".parse::<i32>(), Ok(42));
    assert!("4x".parse::<i32>().is_err());
}

#[test]
fn demo_loops() {
    let mut sum = 0;
    for i in 1..=4 {
        sum += i;
    }
    assert_eq!(sum, 10);

    let mut n = 0;
    let found = loop {
        n += 3;
        if n > 10 {
            break n; // loop может вернуть значение
        }
    };
    assert_eq!(found, 12);

    let t = (1, "два", 3.0);
    let (a, b, c) = t;
    assert_eq!((a, b, c), (1, "два", 3.0));
}
