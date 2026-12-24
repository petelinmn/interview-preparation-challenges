//! Примеры к уроку 2. Запуск: `cargo test l02_ownership::demo -- --nocapture`

#[test]
fn demo_move_and_clone() {
    let a = String::from("hello");
    let b = a.clone(); // явная копия: a осталась жива
    let c = a; // перемещение: a больше нельзя использовать
    println!("{b} {c}");
    assert_eq!(b, c);
}

#[test]
fn demo_copy_types() {
    let x = 5;
    let y = x; // i32: Copy, x остаётся валидной
    assert_eq!(x + y, 10);

    #[derive(Clone, Copy, Debug, PartialEq)]
    struct Point {
        x: i32,
        y: i32,
    }
    let p = Point { x: 1, y: 2 };
    let q = p; // Copy: оба можно использовать
    assert_eq!(p, q);
}

#[test]
fn demo_function_takes_ownership() {
    fn shout(s: String) -> String {
        s.to_uppercase()
    }
    let s = String::from("rust");
    let loud = shout(s); // s перемещена внутрь
    // println!("{s}"); // не скомпилируется
    assert_eq!(loud, "RUST");
}

#[test]
fn demo_mem_take_and_replace() {
    let mut buf = vec![1, 2, 3];
    let old = std::mem::take(&mut buf); // забрали, оставили пустой Vec
    assert_eq!(old, [1, 2, 3]);
    assert!(buf.is_empty());

    let mut name = String::from("old");
    let prev = std::mem::replace(&mut name, String::from("new"));
    assert_eq!((prev.as_str(), name.as_str()), ("old", "new"));

    let mut slot = Some(5);
    let taken = slot.take(); // Option::take: Some -> None
    assert_eq!((taken, slot), (Some(5), None));
}

#[test]
fn demo_partial_move() {
    struct Person {
        name: String,
        age: u32,
    }
    let p = Person {
        name: "Ann".into(),
        age: 30,
    };
    let name = p.name; // забрали поле
    assert_eq!((name.as_str(), p.age), ("Ann", 30)); // age (Copy) всё ещё доступно
}

#[test]
fn demo_for_loops() {
    let v = vec![String::from("a"), String::from("b")];
    for s in &v {
        print!("{s} "); // заимствуем, v жив
    }
    assert_eq!(v.len(), 2);
    let mut total = 0;
    for s in v {
        total += s.len(); // потребляем v
    }
    assert_eq!(total, 2);
}
