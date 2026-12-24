//! Примеры к уроку 19. Запуск: `cargo test l19_testing::demo -- --nocapture`
//!
//! Файл целиком про средства тестирования: он сам написан как набор тестов.
use std::error::Error;

fn divide(a: i32, b: i32) -> i32 {
    if b == 0 {
        panic!("division by zero");
    }
    a / b
}

#[test]
fn demo_assertions() {
    assert!(1 + 1 == 2);
    assert_eq!(divide(7, 2), 3);
    assert_ne!(divide(7, 2), 4);
    let x = 5;
    assert!(x > 0, "x должен быть положительным, а получили {x}");
    assert_eq!(0.1 + 0.2 == 0.3, false); // числа с плавающей точкой точно не сравнивают
    assert!((0.1_f64 + 0.2 - 0.3).abs() < 1e-9);
}

#[test]
#[should_panic(expected = "division by zero")]
fn demo_should_panic() {
    divide(1, 0);
}

#[test]
fn demo_test_returning_result() -> Result<(), Box<dyn Error>> {
    let n: i32 = "42".parse()?; // ? работает: упадёт, если Err
    assert_eq!(n, 42);
    Ok(())
}

#[test]
#[ignore = "долгий тест: запусти `cargo test -- --ignored`"]
fn demo_ignored() {
    std::thread::sleep(std::time::Duration::from_secs(1));
}

#[test]
fn demo_table_driven() {
    let cases = [
        // (вход, ожидание)
        ("", 0),
        ("a", 1),
        ("a b", 2),
        ("  a   b  c ", 3),
    ];
    for (input, want) in cases {
        let got = input.split_whitespace().count();
        assert_eq!(got, want, "вход: {input:?}"); // входные данные видны в сообщении
    }
}

mod geometry {
    pub fn area(w: u32, h: u32) -> u32 {
        w * h
    }
    pub(crate) fn double_area(w: u32, h: u32) -> u32 {
        helper(area(w, h))
    }
    fn helper(x: u32) -> u32 {
        x * 2 // приватная: видна только внутри geometry и его детей
    }

    pub mod shapes {
        pub fn unit_square() -> u32 {
            super::area(1, 1) // super — родительский модуль
        }
    }

    #[cfg(test)]
    mod tests {
        use super::*; // доступ и к приватной helper

        #[test]
        fn helper_doubles() {
            assert_eq!(helper(21), 42);
        }
    }
}

#[test]
fn demo_modules_and_visibility() {
    use geometry::shapes::unit_square;
    assert_eq!(geometry::area(2, 3), 6);
    assert_eq!(geometry::double_area(2, 3), 12);
    assert_eq!(unit_square(), 1);
    // geometry::helper(1); // ошибка: функция приватна
}

// Документационные тесты: пример кода в `///`-комментарии к ПУБЛИЧНОМУ элементу
// библиотеки запускается командой `cargo test --doc`:
//
//     /// ```
//     /// assert_eq!(my_crate::add(2, 2), 4);
//     /// ```
//     pub fn add(a: i32, b: i32) -> i32 { a + b }
