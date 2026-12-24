use super::*;

fn inv() -> Inventory {
    Inventory::new()
}

#[test]
fn error_texts() {
    assert_eq!(
        InvError::UnknownCommand("x".into()).to_string(),
        "unknown command: x"
    );
    assert_eq!(
        InvError::BadArgs("add".into()).to_string(),
        "bad arguments for add"
    );
    assert_eq!(
        InvError::NotFound("pen".into()).to_string(),
        "no such item: pen"
    );
    assert_eq!(
        InvError::Insufficient {
            name: "pen".into(),
            have: 1,
            want: 5
        }
        .to_string(),
        "not enough pen: have 1, want 5"
    );
}

#[test]
fn add_and_list() {
    let mut s = inv();
    assert_eq!(s.exec("add pen 10 150").unwrap(), "added pen x10");
    assert_eq!(s.exec("add apple 3 20").unwrap(), "added apple x3");
    assert_eq!(s.exec("list").unwrap(), "apple x3 @ 20\npen x10 @ 150");
}

#[test]
fn add_accumulates_and_updates_price() {
    let mut s = inv();
    s.exec("add pen 10 150").unwrap();
    assert_eq!(s.exec("add pen 5 200").unwrap(), "added pen x5");
    assert_eq!(s.exec("list").unwrap(), "pen x15 @ 200");
}

#[test]
fn list_empty() {
    assert_eq!(inv().exec("list").unwrap(), "empty");
}

#[test]
fn total_sums_value() {
    let mut s = inv();
    assert_eq!(s.exec("total").unwrap(), "total 0");
    s.exec("add pen 10 150").unwrap();
    s.exec("add apple 3 20").unwrap();
    assert_eq!(s.exec("total").unwrap(), "total 1560");
}

#[test]
fn total_does_not_overflow_u32() {
    let mut s = inv();
    s.exec("add gold 4000000000 3").unwrap();
    assert_eq!(s.exec("total").unwrap(), "total 12000000000");
}

#[test]
fn remove_reduces_and_deletes_at_zero() {
    let mut s = inv();
    s.exec("add pen 10 150").unwrap();
    assert_eq!(s.exec("remove pen 4").unwrap(), "removed pen x4");
    assert_eq!(s.exec("list").unwrap(), "pen x6 @ 150");
    assert_eq!(s.exec("remove pen 6").unwrap(), "removed pen x6");
    assert_eq!(s.exec("list").unwrap(), "empty");
}

#[test]
fn remove_errors() {
    let mut s = inv();
    s.exec("add pen 2 150").unwrap();
    assert_eq!(
        s.exec("remove cup 1"),
        Err(InvError::NotFound("cup".into()))
    );
    assert_eq!(
        s.exec("remove pen 5"),
        Err(InvError::Insufficient {
            name: "pen".into(),
            have: 2,
            want: 5
        })
    );
    assert_eq!(s.exec("list").unwrap(), "pen x2 @ 150"); // остаток не изменился
}

#[test]
fn bad_arguments() {
    let mut s = inv();
    for (line, cmd) in [
        ("add", "add"),
        ("add pen", "add"),
        ("add pen 1", "add"),
        ("add pen x 5", "add"),
        ("add pen 1 y", "add"),
        ("add pen -1 5", "add"),
        ("add pen 0 5", "add"),
        ("add pen 1 5 extra", "add"),
        ("remove", "remove"),
        ("remove pen", "remove"),
        ("remove pen z", "remove"),
        ("remove pen 0", "remove"),
        ("total now", "total"),
        ("list all", "list"),
    ] {
        assert_eq!(s.exec(line), Err(InvError::BadArgs(cmd.into())), "{line:?}");
    }
}

#[test]
fn unknown_and_empty_commands() {
    let mut s = inv();
    assert_eq!(
        s.exec("jump 1 2"),
        Err(InvError::UnknownCommand("jump".into()))
    );
    assert_eq!(s.exec(""), Err(InvError::UnknownCommand(String::new())));
    assert_eq!(s.exec("   "), Err(InvError::UnknownCommand(String::new())));
}

#[test]
fn extra_whitespace_is_ok() {
    let mut s = inv();
    assert_eq!(s.exec("  add   pen   2   10 ").unwrap(), "added pen x2");
}

#[test]
fn script_runs_and_reports() {
    let mut s = inv();
    let out = s.run_script(
        "
        add pen 10 150

        remove pen 3
        remove cup 1
        fly
        total
        ",
    );
    assert_eq!(
        out,
        [
            "ok: added pen x10",
            "ok: removed pen x3",
            "error: no such item: cup",
            "error: unknown command: fly",
            "ok: total 1050",
        ]
    );
    assert!(inv().run_script("").is_empty());
    assert!(inv().run_script("\n  \n").is_empty());
}
