//! Примеры к уроку 3. Запуск: `cargo test l03_borrowing::demo -- --nocapture`

#[test]
fn demo_shared_and_mut() {
    let mut s = String::from("abc");
    let len = {
        let r1 = &s;
        let r2 = &s; // сколько угодно читателей
        r1.len() + r2.len()
    };
    assert_eq!(len, 6);

    let w = &mut s; // один писатель
    w.push('d');
    assert_eq!(s, "abcd"); // w больше не используется, s снова доступна
}

#[test]
fn demo_functions_borrow() {
    fn total_len(parts: &[String]) -> usize {
        parts.iter().map(|p| p.len()).sum()
    }
    fn shout(s: &mut String) {
        *s = s.to_uppercase();
    }
    let mut v = vec![String::from("ab"), String::from("c")];
    assert_eq!(total_len(&v), 3);
    shout(&mut v[0]);
    assert_eq!(v[0], "AB");
}

#[test]
fn demo_slices() {
    let v = [10, 20, 30, 40, 50];
    let mid = &v[1..4];
    assert_eq!(mid, [20, 30, 40]);
    assert_eq!(&v[..2], [10, 20]);
    assert_eq!(&v[3..], [40, 50]);
    assert_eq!(v.get(9), None); // get не паникует

    let text = String::from("hello world");
    let hello: &str = &text[..5];
    assert_eq!(hello, "hello");
}

#[test]
fn demo_str_param_accepts_both() {
    fn count_a(s: &str) -> usize {
        s.matches('a').count()
    }
    let owned = String::from("banana");
    assert_eq!(count_a(&owned), 3); // &String -> &str
    assert_eq!(count_a("aa"), 2); // литерал
}

#[test]
fn demo_iter_mut() {
    let mut v = vec![1, 2, 3];
    for x in &mut v {
        *x *= 10;
    }
    assert_eq!(v, [10, 20, 30]);
    if let Some(last) = v.last_mut() {
        *last = 0;
    }
    assert_eq!(v, [10, 20, 0]);
}
