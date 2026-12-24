use super::*;

fn dog(n: &str) -> Dog {
    Dog {
        name: n.to_string(),
    }
}
fn cat(n: &str) -> Cat {
    Cat {
        name: n.to_string(),
    }
}

#[test]
fn animals_speak() {
    assert_eq!(dog("Rex").speak(), "Rex says woof");
    assert_eq!(cat("Tom").speak(), "Tom says meow");
    assert_eq!(Cow.speak(), "Cow says moo");
    assert_eq!(dog("Rex").name(), "Rex");
    assert_eq!(Cow.sound(), "moo");
}

#[test]
fn chorus_mixes_types() {
    let zoo: Vec<Box<dyn Animal>> = vec![Box::new(dog("Rex")), Box::new(cat("Tom")), Box::new(Cow)];
    assert_eq!(chorus(&zoo), "Rex says woof; Tom says meow; Cow says moo");
    let one: Vec<Box<dyn Animal>> = vec![Box::new(Cow)];
    assert_eq!(chorus(&one), "Cow says moo");
    assert_eq!(chorus(&[]), "");
}

#[test]
fn introduce_uppercases() {
    assert_eq!(introduce(&dog("Rex")), "REX SAYS WOOF");
    assert_eq!(introduce(&Cow), "COW SAYS MOO");
}

#[test]
fn vec2_add_and_mul() {
    let a = Vec2 { x: 1.0, y: 2.0 };
    let b = Vec2 { x: 3.0, y: -4.0 };
    assert_eq!(a + b, Vec2 { x: 4.0, y: -2.0 });
    assert_eq!(a * 2.5, Vec2 { x: 2.5, y: 5.0 });
    assert_eq!(a * 0.0, Vec2 { x: 0.0, y: 0.0 });
}

#[test]
fn vec2_display() {
    assert_eq!(Vec2 { x: 1.0, y: 2.0 }.to_string(), "(1, 2)");
    assert_eq!(Vec2 { x: 1.5, y: -2.0 }.to_string(), "(1.5, -2)");
    assert_eq!(format!("{}", Vec2::default()), "(0, 0)");
}

#[test]
fn vec2_from_tuple() {
    let v: Vec2 = (1.0, 2.0).into();
    assert_eq!(v, Vec2 { x: 1.0, y: 2.0 });
    assert_eq!(Vec2::from((0.5, 0.25)), Vec2 { x: 0.5, y: 0.25 });
}

#[test]
fn total_sums() {
    let vs = [
        Vec2 { x: 1.0, y: 1.0 },
        Vec2 { x: 2.0, y: 3.0 },
        Vec2 { x: -1.0, y: 0.5 },
    ];
    assert_eq!(total(&vs), Vec2 { x: 2.0, y: 4.5 });
    assert_eq!(total(&[]), Vec2::default());
}
