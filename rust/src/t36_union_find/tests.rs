use super::*;

#[test]
fn starts_with_singletons() {
    let mut uf = UnionFind::new(4);
    assert_eq!(uf.count(), 4);
    assert!(!uf.connected(0, 1));
    assert!(uf.connected(2, 2));
    assert_eq!(uf.size_of(3), 1);
}

#[test]
fn union_merges_and_reports_novelty() {
    let mut uf = UnionFind::new(6);
    assert!(uf.union(0, 1));
    assert!(uf.union(1, 2));
    assert!(!uf.union(0, 2));
    assert!(uf.union(3, 4));
    assert_eq!(uf.count(), 3);
    assert!(uf.connected(0, 2));
    assert!(!uf.connected(0, 3));
    assert_eq!(uf.size_of(1), 3);
    assert_eq!(uf.size_of(4), 2);
    assert_eq!(uf.size_of(5), 1);
    uf.union(2, 3);
    assert_eq!(uf.size_of(0), 5);
    assert_eq!(uf.count(), 2);
}

#[test]
fn union_with_itself_is_a_noop() {
    let mut uf = UnionFind::new(3);
    assert!(!uf.union(1, 1));
    assert_eq!(uf.count(), 3);
}

#[test]
#[should_panic(expected = "index out of bounds")]
fn find_out_of_range_panics() {
    let mut uf = UnionFind::new(3);
    uf.find(3);
}

#[test]
fn long_chains_do_not_overflow_the_stack() {
    let n = 200_000;
    let mut uf = UnionFind::new(n);
    for i in 0..n - 1 {
        uf.union(i, i + 1);
    }
    assert_eq!(uf.count(), 1);
    assert!(uf.connected(0, n - 1));
    assert_eq!(uf.size_of(n / 2), n);
}

#[test]
fn many_random_unions_stay_consistent() {
    let n = 500;
    let mut uf = UnionFind::new(n);
    let mut seed = 99u64;
    let mut label: Vec<usize> = (0..n).collect();
    for _ in 0..2000 {
        seed = seed
            .wrapping_mul(6364136223846793005)
            .wrapping_add(1442695040888963407);
        let a = (seed >> 33) as usize % n;
        let b = (seed >> 13) as usize % n;
        uf.union(a, b);
        let (la, lb) = (label[a], label[b]);
        if la != lb {
            for l in label.iter_mut() {
                if *l == lb {
                    *l = la;
                }
            }
        }
    }
    for a in (0..n).step_by(7) {
        for b in (0..n).step_by(11) {
            assert_eq!(uf.connected(a, b), label[a] == label[b]);
        }
    }
    let distinct: std::collections::HashSet<_> = label.iter().collect();
    assert_eq!(uf.count(), distinct.len());
}

#[test]
fn components_are_sorted() {
    let comps = components(8, &[(5, 1), (0, 6), (6, 3), (7, 7)]);
    assert_eq!(
        comps,
        vec![vec![0, 3, 6], vec![1, 5], vec![2], vec![4], vec![7]]
    );
    assert_eq!(components(0, &[]), Vec::<Vec<usize>>::new());
}

#[test]
fn kruskal_builds_minimum_spanning_tree() {
    let edges = [
        (0, 1, 4),
        (0, 2, 3),
        (1, 2, 1),
        (1, 3, 2),
        (2, 3, 4),
        (3, 4, 2),
        (4, 5, 6),
        (3, 5, 7),
    ];
    let (total, chosen) = kruskal(6, &edges);
    assert_eq!(total, 1 + 2 + 2 + 3 + 6);
    assert_eq!(chosen.len(), 5);
    assert_eq!(chosen[0], (1, 2, 1));
}

#[test]
fn kruskal_handles_forests_loops_and_duplicates() {
    let edges = [(0, 1, 5), (0, 1, 2), (1, 1, 0), (2, 3, 7), (3, 2, 7)];
    let (total, chosen) = kruskal(5, &edges);
    assert_eq!(total, 2 + 7);
    assert_eq!(chosen, vec![(0, 1, 2), (2, 3, 7)]);
    assert_eq!(kruskal(3, &[]), (0, vec![]));
}

#[test]
fn kruskal_is_deterministic_on_ties() {
    let edges = [(2, 3, 1), (0, 1, 1), (1, 2, 1), (0, 2, 1)];
    let (total, chosen) = kruskal(4, &edges);
    assert_eq!(total, 3);
    assert_eq!(chosen, vec![(0, 1, 1), (0, 2, 1), (2, 3, 1)]);
}
