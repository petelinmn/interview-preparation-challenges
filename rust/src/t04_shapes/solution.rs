// ============================================================================
// РЕШЕНИЕ задачи 4. Не подглядывай, пока не попробуешь сам :)
// ============================================================================
//
// Вопросы интервьюеру:
//   - Набор фигур закрыт? Тогда enum Shape + match быстрее и проще (без heap и
//     vtable). Трейт-объекты нужны, когда типы добавляют сторонние крейты.
//
// Разбор.
//   - Конструкторы возвращают Option и защищают инварианты: поля приватные,
//     создать «битый» треугольник нельзя. NaN отсекается тем, что проверки
//     пишутся как «> 0.0» (для NaN они ложны).
//   - dyn Shape — динамическая диспетчеризация через vtable: один Vec держит
//     разные типы, но вызов — косвенный. impl Shape / дженерик —
//     мономорфизация: быстрее, но один конкретный тип на вызов.
//   - Box<dyn Shape> нужен, потому что у фигур разный размер, а элемент Vec
//     должен иметь известный размер.
//   - largest возвращает &dyn Shape (заимствование из слайса): lifetime
//     выводится из аргумента. Сравнение f64 — через «>», а не Ord; при равенстве
//     побеждает первая, так как замена только при строго большем.
//   - describe принимает &impl Shape: статическая диспетчеризация. Для &dyn
//     Shape нужно было бы писать &(impl Shape + ?Sized).
//
// Что обычно спрашивают дальше:
//   - Object safety: почему трейт с методом, возвращающим Self, нельзя в dyn?
//   - Как добавить Display для всех Shape?
// ============================================================================

pub trait Shape {
    fn area(&self) -> f64;
    fn perimeter(&self) -> f64;
    fn name(&self) -> &'static str;
}

pub struct Circle {
    radius: f64,
}
pub struct Rect {
    width: f64,
    height: f64,
}
pub struct Triangle {
    a: f64,
    b: f64,
    c: f64,
}

impl Circle {
    pub fn new(radius: f64) -> Option<Circle> {
        (radius > 0.0).then_some(Circle { radius })
    }
}
impl Rect {
    pub fn new(width: f64, height: f64) -> Option<Rect> {
        (width > 0.0 && height > 0.0).then_some(Rect { width, height })
    }
}
impl Triangle {
    pub fn new(a: f64, b: f64, c: f64) -> Option<Triangle> {
        let positive = a > 0.0 && b > 0.0 && c > 0.0;
        let valid = a + b > c && a + c > b && b + c > a;
        (positive && valid).then_some(Triangle { a, b, c })
    }
}

impl Shape for Circle {
    fn area(&self) -> f64 {
        std::f64::consts::PI * self.radius * self.radius
    }
    fn perimeter(&self) -> f64 {
        2.0 * std::f64::consts::PI * self.radius
    }
    fn name(&self) -> &'static str {
        "circle"
    }
}

impl Shape for Rect {
    fn area(&self) -> f64 {
        self.width * self.height
    }
    fn perimeter(&self) -> f64 {
        2.0 * (self.width + self.height)
    }
    fn name(&self) -> &'static str {
        "rect"
    }
}

impl Shape for Triangle {
    fn area(&self) -> f64 {
        let s = self.perimeter() / 2.0;
        (s * (s - self.a) * (s - self.b) * (s - self.c)).sqrt()
    }
    fn perimeter(&self) -> f64 {
        self.a + self.b + self.c
    }
    fn name(&self) -> &'static str {
        "triangle"
    }
}

pub fn total_area(shapes: &[Box<dyn Shape>]) -> f64 {
    shapes.iter().map(|s| s.area()).sum()
}

pub fn largest(shapes: &[Box<dyn Shape>]) -> Option<&dyn Shape> {
    let mut best: Option<&dyn Shape> = None;
    for shape in shapes {
        match best {
            Some(current) if shape.area() <= current.area() => {}
            _ => best = Some(shape.as_ref()),
        }
    }
    best
}

pub fn describe(shape: &impl Shape) -> String {
    format!(
        "{}: area={:.2}, perimeter={:.2}",
        shape.name(),
        shape.area(),
        shape.perimeter()
    )
}
