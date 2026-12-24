use super::*;

fn sample() -> Graph {
    // 0 -1-> 1 -2-> 2 ; 0 -10-> 2 ; 2 -1-> 3 ; 4 изолирован
    let mut g = Graph::new(5);
    g.add_edge(0, 1, 1).unwrap();
    g.add_edge(1, 2, 2).unwrap();
    g.add_edge(0, 2, 10).unwrap();
    g.add_edge(2, 3, 1).unwrap();
    g
}

#[test]
fn distances_with_unreachable_nodes() {
    assert_eq!(
        sample().shortest_distances(0).unwrap(),
        vec![Some(0), Some(1), Some(3), Some(4), None]
    );
    assert_eq!(
        sample().shortest_distances(2).unwrap(),
        vec![None, None, Some(0), Some(1), None]
    );
}

#[test]
fn shortest_path_prefers_the_cheaper_longer_route() {
    assert_eq!(
        sample().shortest_path(0, 3).unwrap(),
        Some((4, vec![0, 1, 2, 3]))
    );
    assert_eq!(sample().shortest_path(0, 4).unwrap(), None);
    assert_eq!(sample().shortest_path(3, 0).unwrap(), None);
    assert_eq!(sample().shortest_path(2, 2).unwrap(), Some((0, vec![2])));
}

#[test]
fn out_of_range_nodes_are_errors() {
    let mut g = Graph::new(3);
    assert_eq!(g.add_edge(0, 3, 1), Err(GraphError::OutOfRange(3)));
    assert_eq!(g.add_edge(9, 0, 1), Err(GraphError::OutOfRange(9)));
    assert_eq!(g.add_undirected(0, 5, 1), Err(GraphError::OutOfRange(5)));
    assert_eq!(g.shortest_distances(3), Err(GraphError::OutOfRange(3)));
    assert_eq!(g.shortest_path(0, 7), Err(GraphError::OutOfRange(7)));
    assert_eq!(g.reachable_count(8), Err(GraphError::OutOfRange(8)));
}

#[test]
fn undirected_edges_work_both_ways() {
    let mut g = Graph::new(3);
    g.add_undirected(0, 1, 5).unwrap();
    g.add_undirected(1, 2, 7).unwrap();
    assert_eq!(g.shortest_path(2, 0).unwrap(), Some((12, vec![2, 1, 0])));
}

#[test]
fn zero_weights_parallel_edges_and_self_loops() {
    let mut g = Graph::new(3);
    g.add_edge(0, 0, 0).unwrap();
    g.add_edge(0, 1, 0).unwrap();
    g.add_edge(1, 0, 0).unwrap();
    g.add_edge(1, 2, 9).unwrap();
    g.add_edge(1, 2, 4).unwrap();
    g.add_edge(0, 2, 5).unwrap();
    assert_eq!(
        g.shortest_distances(0).unwrap(),
        vec![Some(0), Some(0), Some(4)]
    );
}

#[test]
fn huge_weights_do_not_overflow() {
    let mut g = Graph::new(3);
    g.add_edge(0, 1, u64::MAX).unwrap();
    g.add_edge(1, 2, u64::MAX).unwrap();
    let d = g.shortest_distances(0).unwrap();
    assert_eq!(d[1], Some(u64::MAX));
    assert_eq!(d[2], Some(u64::MAX));
}

#[test]
fn reachable_count_includes_the_source() {
    assert_eq!(sample().reachable_count(0).unwrap(), 4);
    assert_eq!(sample().reachable_count(4).unwrap(), 1);
    assert_eq!(sample().reachable_count(3).unwrap(), 1);
}

#[test]
fn grid_graph_is_solved_quickly() {
    let n = 150usize;
    let mut g = Graph::new(n * n);
    for r in 0..n {
        for c in 0..n {
            let id = r * n + c;
            if c + 1 < n {
                g.add_undirected(id, id + 1, 1 + ((r + c) % 3) as u64)
                    .unwrap();
            }
            if r + 1 < n {
                g.add_undirected(id, id + n, 1 + ((r * c) % 4) as u64)
                    .unwrap();
            }
        }
    }
    let (dist, path) = g.shortest_path(0, n * n - 1).unwrap().unwrap();
    assert_eq!(path.first(), Some(&0));
    assert_eq!(path.last(), Some(&(n * n - 1)));
    assert!(dist >= 2 * (n as u64 - 1));
    assert_eq!(g.reachable_count(0).unwrap(), n * n);
}

#[test]
fn long_chain_does_not_overflow_the_stack() {
    let n = 200_000;
    let mut g = Graph::new(n);
    for i in 0..n - 1 {
        g.add_edge(i, i + 1, 1).unwrap();
    }
    assert_eq!(g.shortest_distances(0).unwrap()[n - 1], Some(n as u64 - 1));
}

#[test]
fn path_length_matches_sum_of_edges() {
    let g = sample();
    let (dist, path) = g.shortest_path(0, 3).unwrap().unwrap();
    let weights = [(0, 1, 1), (1, 2, 2), (2, 3, 1)];
    let sum: u64 = path
        .windows(2)
        .map(|w| {
            weights
                .iter()
                .find(|e| e.0 == w[0] && e.1 == w[1])
                .unwrap()
                .2
        })
        .sum();
    assert_eq!(dist, sum);
}
