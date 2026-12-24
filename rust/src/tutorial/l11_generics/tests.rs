use super::*;

#[test]
fn stack_lifo() {
    let mut s: Stack<i32> = Stack::new();
    assert!(s.is_empty());
    assert_eq!(s.pop(), None);
    assert_eq!(s.peek(), None);
    s.push(1);
    s.push(2);
    assert_eq!(s.len(), 2);
    assert_eq!(s.peek(), Some(&2));
    assert_eq!(s.len(), 2); // peek не снимает
    assert_eq!(s.pop(), Some(2));
    assert_eq!(s.pop(), Some(1));
    assert_eq!(s.pop(), None);
    assert!(s.is_empty());
}

#[test]
fn stack_of_strings_and_non_copy() {
    let mut s = Stack::new();
    s.push("a".to_string());
    s.push("b".to_string());
    assert_eq!(s.peek().map(|x| x.as_str()), Some("b"));
    assert_eq!(s.pop(), Some("b".to_string()));
}

#[test]
fn pair_larger_and_show() {
    let p = Pair { a: 3, b: 9 };
    assert_eq!(*p.larger(), 9);
    assert_eq!(p.show(), "a=3, b=9");
    let q = Pair {
        a: "zed".to_string(),
        b: "abc".to_string(),
    };
    assert_eq!(q.larger(), "zed");
    let eq = Pair { a: 1.5, b: 1.5 };
    assert!(std::ptr::eq(eq.larger(), &eq.a), "при равенстве вернуть a");
}

#[test]
fn largest_cases() {
    assert_eq!(largest(&[3, 9, 2]), Some(9));
    assert_eq!(largest(&[1.5, -2.0]), Some(1.5));
    assert_eq!(largest(&['x', 'b']), Some('x'));
    assert_eq!(largest::<i32>(&[]), None);
    assert_eq!(largest(&[-5]), Some(-5));
}

#[test]
fn count_if_cases() {
    assert_eq!(count_if(&[1, 2, 3, 4], |x| x % 2 == 0), 2);
    assert_eq!(count_if(&["a", "bb", "cc"], |s| s.len() == 2), 2);
    assert_eq!(count_if::<i32, _>(&[], |_| true), 0);
}

#[test]
fn swap_pair_cases() {
    assert_eq!(swap_pair((1, "a")), ("a", 1));
    assert_eq!(
        swap_pair((String::from("s"), 2.5)),
        (2.5, String::from("s"))
    );
}

#[test]
fn join_display_cases() {
    assert_eq!(join_display(&[1, 2, 3]), "1, 2, 3");
    assert_eq!(join_display(&["a"]), "a");
    assert_eq!(join_display::<i32>(&[]), "");
    assert_eq!(join_display(&[1.5, 2.0]), "1.5, 2");
}

#[test]
fn sum_all_cases() {
    assert_eq!(sum_all(&[1, 2, 3]), 6);
    assert_eq!(sum_all(&[0.5, 0.25]), 0.75);
    assert_eq!(sum_all::<u8>(&[]), 0);
    assert_eq!(sum_all(&[200_u8, 55]), 255);
}
