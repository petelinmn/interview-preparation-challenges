package trie

type node[V any] struct {
	children map[rune]*node[V]
	value    V
	terminal bool
}

// Trie — префиксное дерево со значениями.
type Trie[V any] struct {
	root  *node[V]
	count int
}
