//! Примеры к уроку 10. Запуск: `cargo test l10_traits::demo -- --nocapture`
use std::fmt;
use std::ops::{Add, AddAssign, Mul, Neg};

trait Shape {
    fn area(&self) -> f64;
    fn label(&self) -> String {
        format!("фигура площадью {:.1}", self.area()) // реализация по умолчанию
    }
}

struct Square(f64);
struct Circle(f64);

impl Shape for Square {
    fn area(&self) -> f64 {
        self.0 * self.0
    }
}
impl Shape for Circle {
    fn area(&self) -> f64 {
        3.0 * self.0 * self.0
    }
    fn label(&self) -> String {
        "круг".to_string() // переопределили
    }
}

#[test]
fn demo_dyn_dispatch() {
    let shapes: Vec<Box<dyn Shape>> = vec![Box::new(Square(2.0)), Box::new(Circle(1.0))];
    let total: f64 = shapes.iter().map(|s| s.area()).sum();
    assert_eq!(total, 7.0);
    assert_eq!(shapes[0].label(), "фигура площадью 4.0");
    assert_eq!(shapes[1].label(), "круг");
}

#[test]
fn demo_static_dispatch() {
    fn double_area<T: Shape>(s: &T) -> f64 {
        s.area() * 2.0
    }
    fn describe(s: &impl Shape) -> String {
        s.label()
    }
    fn make() -> impl Shape {
        Square(3.0) // вернуть «какой-то Shape», тип скрыт
    }
    assert_eq!(double_area(&Square(1.0)), 2.0);
    assert_eq!(describe(&Circle(2.0)), "круг");
    assert_eq!(make().area(), 9.0);
}

#[derive(Debug, Clone, Copy, PartialEq)]
struct V(i32, i32);

impl Add for V {
    type Output = V;
    fn add(self, o: V) -> V {
        V(self.0 + o.0, self.1 + o.1)
    }
}
impl Mul<i32> for V {
    type Output = V;
    fn mul(self, k: i32) -> V {
        V(self.0 * k, self.1 * k)
    }
}
impl Neg for V {
    type Output = V;
    fn neg(self) -> V {
        V(-self.0, -self.1)
    }
}
impl AddAssign for V {
    fn add_assign(&mut self, o: V) {
        self.0 += o.0;
        self.1 += o.1;
    }
}
impl fmt::Display for V {
    fn fmt(&self, f: &mut fmt::Formatter) -> fmt::Result {
        write!(f, "<{}, {}>", self.0, self.1)
    }
}
impl From<(i32, i32)> for V {
    fn from(t: (i32, i32)) -> V {
        V(t.0, t.1)
    }
}

#[test]
fn demo_operators_display_from() {
    let mut a = V(1, 2) + V(3, 4);
    assert_eq!(a, V(4, 6));
    assert_eq!(a * 2, V(8, 12));
    assert_eq!(-a, V(-4, -6));
    a += V(1, 1);
    assert_eq!(a.to_string(), "<5, 7>"); // Display даёт to_string()
    let b: V = (7, 8).into(); // From даёт Into
    assert_eq!(b, V(7, 8));
    assert_eq!(format!("{b}"), "<7, 8>");
}

#[test]
fn demo_into_param() {
    fn greet(name: impl Into<String>) -> String {
        let n: String = name.into();
        format!("hi {n}")
    }
    assert_eq!(greet("ann"), "hi ann"); // &str
    assert_eq!(greet(String::from("bob")), "hi bob"); // String
}

#[test]
fn demo_extension_trait() {
    // Свой трейт для чужого типа (трейт наш, значит можно)
    trait Shout {
        fn shout(&self) -> String;
    }
    impl Shout for str {
        fn shout(&self) -> String {
            format!("{}!", self.to_uppercase())
        }
    }
    assert_eq!("hey".shout(), "HEY!");
}

#[test]
fn demo_trait_bound_generic() {
    fn largest_label<T: PartialOrd + fmt::Display>(a: T, b: T) -> String {
        if a >= b { a.to_string() } else { b.to_string() }
    }
    assert_eq!(largest_label(3, 9), "9");
    assert_eq!(largest_label("b", "a"), "b");
}
