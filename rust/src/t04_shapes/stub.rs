// ============================================================================
// Задача 4: трейты и динамическая диспетчеризация
// ============================================================================
//
// Контекст. Редактор рисует фигуры. Нужен общий интерфейс и функции,
// работающие с набором разных фигур.
//
// Требования:
//   1. Трейт Shape с методами area(&self) -> f64, perimeter(&self) -> f64 и
//      name(&self) -> &'static str.
//   2. Реализуй (заполни тела заготовок) его для Circle { radius }, Rect { width, height } и
//      Triangle { a, b, c } (длины сторон). Названия: "circle", "rect",
//      "triangle". Площадь треугольника — по формуле Герона.
//   3. Triangle::new(a, b, c) возвращает None, если стороны неположительные или
//      нарушено неравенство треугольника (сумма двух сторон > третьей).
//      Circle::new и Rect::new — None для неположительных размеров.
//   4. total_area(shapes: &[Box<dyn Shape>]) — сумма площадей.
//   5. largest(shapes: &[Box<dyn Shape>]) -> Option<&dyn Shape> — фигура с
//      наибольшей площадью (первая при равенстве); None для пустого списка.
//   6. describe(shape: &impl Shape) -> String — "{name}: area={:.2}, perimeter={:.2}".
//
// Подумай, прежде чем писать:
//   - Какие вопросы задать интервьюеру? (Нужен ли enum вместо трейта: набор
//     фигур закрыт или открыт? Важна ли скорость?)
//   - Чем dyn Shape отличается от impl Shape / дженерика? Что такое vtable?
//   - Почему f64 нельзя сравнивать через Ord и что использовать (partial_cmp)?
//
// Проверка:  cargo test t04_shapes
//            cargo test --features solution t04_shapes   (против решения)
//
// Подсказки, если застрянешь (читай по одной):
//   1. Box<dyn Shape> хранит разные типы в одном Vec.
//   2. iter().map(|s| s.area()).sum::<f64>().
//   3. Для largest — перебор с «строго больше», чтобы побеждала первая.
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
        todo!()
    }
}
impl Rect {
    pub fn new(width: f64, height: f64) -> Option<Rect> {
        todo!()
    }
}
impl Triangle {
    pub fn new(a: f64, b: f64, c: f64) -> Option<Triangle> {
        todo!()
    }
}

// TODO: реализуй методы трейта для трёх фигур.
impl Shape for Circle {
    fn area(&self) -> f64 {
        todo!()
    }
    fn perimeter(&self) -> f64 {
        todo!()
    }
    fn name(&self) -> &'static str {
        todo!()
    }
}
impl Shape for Rect {
    fn area(&self) -> f64 {
        todo!()
    }
    fn perimeter(&self) -> f64 {
        todo!()
    }
    fn name(&self) -> &'static str {
        todo!()
    }
}
impl Shape for Triangle {
    fn area(&self) -> f64 {
        todo!()
    }
    fn perimeter(&self) -> f64 {
        todo!()
    }
    fn name(&self) -> &'static str {
        todo!()
    }
}

pub fn total_area(shapes: &[Box<dyn Shape>]) -> f64 {
    todo!()
}

pub fn largest(shapes: &[Box<dyn Shape>]) -> Option<&dyn Shape> {
    todo!()
}

pub fn describe(shape: &impl Shape) -> String {
    todo!()
}
