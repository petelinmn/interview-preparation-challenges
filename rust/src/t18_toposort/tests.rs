use super::*;

fn s(v: &[&str]) -> Vec<String> {
    v.iter().map(|x| x.to_string()).collect()
}

#[test]
fn orders_dependencies_before_dependents() {
    let tasks = vec![
        ("app", vec!["lib", "util"]),
        ("lib", vec!["core"]),
        ("util", vec!["core"]),
        ("core", vec![]),
    ];
    assert_eq!(
        topo_sort(&tasks).unwrap(),
        s(&["core", "lib", "util", "app"])
    );
}

#[test]
fn ties_are_broken_alphabetically() {
    let tasks = vec![
        ("c", vec![]),
        ("a", vec![]),
        ("b", vec![]),
        ("z", vec!["a"]),
    ];
    assert_eq!(topo_sort(&tasks).unwrap(), s(&["a", "b", "c", "z"]));
}

#[test]
fn smaller_name_wins_only_among_ready_tasks() {
    let tasks = vec![("a", vec!["z"]), ("z", vec![]), ("b", vec![])];
    assert_eq!(topo_sort(&tasks).unwrap(), s(&["b", "z", "a"]));
}

#[test]
fn duplicate_dependencies_are_harmless() {
    let tasks = vec![("a", vec!["b", "b", "b"]), ("b", vec![])];
    assert_eq!(topo_sort(&tasks).unwrap(), s(&["b", "a"]));
}

#[test]
fn empty_input_is_fine() {
    assert_eq!(topo_sort(&[]).unwrap(), Vec::<String>::new());
    assert_eq!(levels(&[]).unwrap(), Vec::<Vec<String>>::new());
}

#[test]
fn reports_cycles_with_everything_blocked() {
    let tasks = vec![
        ("a", vec!["b"]),
        ("b", vec!["c"]),
        ("c", vec!["a"]),
        ("d", vec!["a"]),
        ("ok", vec![]),
    ];
    assert_eq!(
        topo_sort(&tasks),
        Err(TopoError::Cycle(s(&["a", "b", "c", "d"])))
    );
}

#[test]
fn self_dependency_is_a_cycle() {
    let tasks = vec![("a", vec!["a"])];
    assert_eq!(topo_sort(&tasks), Err(TopoError::Cycle(s(&["a"]))));
}

#[test]
fn duplicate_and_unknown_are_reported_before_cycles() {
    let dup = vec![("a", vec![]), ("a", vec![])];
    assert_eq!(topo_sort(&dup), Err(TopoError::Duplicate("a".into())));

    let unknown = vec![("a", vec!["b"]), ("b", vec!["a"]), ("c", vec!["ghost"])];
    assert_eq!(
        topo_sort(&unknown),
        Err(TopoError::UnknownDependency {
            task: "c".into(),
            dep: "ghost".into()
        })
    );
}

#[test]
fn levels_group_independent_tasks() {
    let tasks = vec![
        ("app", vec!["lib", "util"]),
        ("lib", vec!["core"]),
        ("util", vec!["core"]),
        ("core", vec![]),
        ("docs", vec![]),
    ];
    assert_eq!(
        levels(&tasks).unwrap(),
        vec![s(&["core", "docs"]), s(&["lib", "util"]), s(&["app"])]
    );
}

#[test]
fn levels_report_the_same_errors() {
    assert_eq!(
        levels(&[("a", vec!["b"]), ("b", vec!["a"])]),
        Err(TopoError::Cycle(s(&["a", "b"])))
    );
    assert_eq!(
        levels(&[("a", vec![]), ("a", vec![])]),
        Err(TopoError::Duplicate("a".into()))
    );
}

#[test]
fn long_chain_does_not_overflow_the_stack() {
    let names: Vec<String> = (0..50_000).map(|i| format!("n{i:06}")).collect();
    let tasks: Vec<(&str, Vec<&str>)> = (0..names.len())
        .map(|i| {
            let deps = if i == 0 {
                vec![]
            } else {
                vec![names[i - 1].as_str()]
            };
            (names[i].as_str(), deps)
        })
        .collect();
    let order = topo_sort(&tasks).unwrap();
    assert_eq!(order.len(), 50_000);
    assert_eq!(order[0], "n000000");
    assert_eq!(order[49_999], "n049999");
    assert_eq!(levels(&tasks).unwrap().len(), 50_000);
}
