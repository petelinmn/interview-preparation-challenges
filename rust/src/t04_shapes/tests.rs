use super::*;

fn close(a: f64, b: f64) -> bool {
    (a - b).abs() < 1e-9
}

#[test]
fn constructors_validate() {
    assert!(Circle::new(1.0).is_some());
    assert!(Circle::new(0.0).is_none());
    assert!(Circle::new(-1.0).is_none());
    assert!(Circle::new(f64::NAN).is_none());
    assert!(Rect::new(2.0, 3.0).is_some());
    assert!(Rect::new(0.0, 3.0).is_none());
    assert!(Rect::new(2.0, -3.0).is_none());
    assert!(Triangle::new(3.0, 4.0, 5.0).is_some());
    assert!(Triangle::new(1.0, 2.0, 3.0).is_none());
    assert!(Triangle::new(1.0, 1.0, 5.0).is_none());
    assert!(Triangle::new(0.0, 1.0, 1.0).is_none());
    assert!(Triangle::new(-3.0, 4.0, 5.0).is_none());
}

#[test]
fn areas_and_perimeters() {
    let circle = Circle::new(2.0).unwrap();
    assert!(close(circle.area(), std::f64::consts::PI * 4.0));
    assert!(close(circle.perimeter(), 4.0 * std::f64::consts::PI));

    let rect = Rect::new(2.0, 3.0).unwrap();
    assert!(close(rect.area(), 6.0));
    assert!(close(rect.perimeter(), 10.0));

    let triangle = Triangle::new(3.0, 4.0, 5.0).unwrap();
    assert!(close(triangle.area(), 6.0));
    assert!(close(triangle.perimeter(), 12.0));
}

#[test]
fn names() {
    assert_eq!(Circle::new(1.0).unwrap().name(), "circle");
    assert_eq!(Rect::new(1.0, 1.0).unwrap().name(), "rect");
    assert_eq!(Triangle::new(3.0, 4.0, 5.0).unwrap().name(), "triangle");
}

fn sample() -> Vec<Box<dyn Shape>> {
    vec![
        Box::new(Rect::new(2.0, 3.0).unwrap()),
        Box::new(Triangle::new(3.0, 4.0, 5.0).unwrap()),
        Box::new(Rect::new(1.0, 6.0).unwrap()),
    ]
}

#[test]
fn total_area_sums_different_types() {
    assert!(close(total_area(&sample()), 18.0));
    assert!(close(total_area(&[]), 0.0));
}

#[test]
fn largest_picks_the_first_on_ties() {
    let shapes = sample();
    let best = largest(&shapes).unwrap();
    assert_eq!(best.name(), "rect");
    assert!(close(best.area(), 6.0));
    // Первый из равных по площади — прямоугольник 2x3, а не треугольник.
    assert!(close(best.perimeter(), 10.0));
}

#[test]
fn largest_of_empty_is_none() {
    assert!(largest(&[]).is_none());
}

#[test]
fn largest_finds_the_bigger_circle() {
    let shapes: Vec<Box<dyn Shape>> = vec![
        Box::new(Rect::new(1.0, 1.0).unwrap()),
        Box::new(Circle::new(10.0).unwrap()),
    ];
    assert_eq!(largest(&shapes).unwrap().name(), "circle");
}

#[test]
fn describe_formats_two_decimals() {
    let rect = Rect::new(2.0, 3.5).unwrap();
    assert_eq!(describe(&rect), "rect: area=7.00, perimeter=11.00");
    let circle = Circle::new(1.0).unwrap();
    assert_eq!(describe(&circle), "circle: area=3.14, perimeter=6.28");
}
