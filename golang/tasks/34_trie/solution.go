//go:build solution

package trie

import "slices"

// ============================================================================
// РЕШЕНИЕ задачи 34. Не подглядывай, пока не попробуешь сам :)
// ============================================================================
//
// Вопросы интервьюеру: объём, веса/топ-K, конкурентность, нужен ли
// компактный radix tree.
//
// Разбор.
//   - Узел хранит map[rune]*node: идём по РУНАМ (range по строке), поэтому
//     юникод работает корректно; по байтам сломались бы «я» и эмодзи.
//   - Лексикографический порядок: у map порядок случайный, поэтому перед
//     обходом ключи детей собираем в срез и сортируем (slices.Sort).
//   - Delete рекурсивно спускается и на возврате решает, можно ли удалить
//     дочерний узел: он пуст, если не терминальный и без детей. Так цепочка
//     "c-a-r-t" при удалении "cart" схлопывается до "car", но не трогает
//     "car". Без очистки дерево только растёт.
//   - WithPrefix: спуск до узла префикса, затем DFS с накоплением []rune;
//     остановка по limit прямо в обходе (а не обрезка результата).
//   - Longest: идём по s, запоминая последнюю терминальную позицию.
//   - Пустая строка — терминальный корень.
//
// Что обычно спрашивают дальше:
//   - Radix tree, double-array trie, fuzzy-поиск (расстояние Левенштейна),
//     топ-K по частоте (хранить в узле лучшие K).
// ============================================================================

func newNode[V any]() *node[V] { return &node[V]{} }

func New[V any]() *Trie[V] { return &Trie[V]{root: newNode[V]()} }

func (t *Trie[V]) find(key string) *node[V] {
	n := t.root
	for _, r := range key {
		n = n.children[r]
		if n == nil {
			return nil
		}
	}
	return n
}

func (t *Trie[V]) Put(key string, v V) {
	n := t.root
	for _, r := range key {
		next := n.children[r]
		if next == nil {
			if n.children == nil {
				n.children = make(map[rune]*node[V])
			}
			next = newNode[V]()
			n.children[r] = next
		}
		n = next
	}
	if !n.terminal {
		t.count++
	}
	n.terminal = true
	n.value = v
}

func (t *Trie[V]) Get(key string) (V, bool) {
	if n := t.find(key); n != nil && n.terminal {
		return n.value, true
	}
	var zero V
	return zero, false
}

func (t *Trie[V]) Has(key string) bool {
	_, ok := t.Get(key)
	return ok
}

func (t *Trie[V]) Len() int { return t.count }

func (t *Trie[V]) Delete(key string) bool {
	runes := []rune(key)
	var del func(n *node[V], i int) (removed, prune bool)
	del = func(n *node[V], i int) (bool, bool) {
		if i == len(runes) {
			if !n.terminal {
				return false, false
			}
			var zero V
			n.terminal, n.value = false, zero
			return true, len(n.children) == 0
		}
		child := n.children[runes[i]]
		if child == nil {
			return false, false
		}
		removed, prune := del(child, i+1)
		if prune {
			delete(n.children, runes[i])
		}
		return removed, removed && prune && !n.terminal && len(n.children) == 0
	}
	removed, _ := del(t.root, 0)
	if removed {
		t.count--
	}
	return removed
}

func (t *Trie[V]) WithPrefix(prefix string, limit int) []string {
	out := []string{}
	n := t.find(prefix)
	if n == nil {
		return out
	}
	buf := []rune(prefix)
	var walk func(n *node[V]) bool
	walk = func(n *node[V]) bool {
		if n.terminal {
			out = append(out, string(buf))
			if limit > 0 && len(out) >= limit {
				return false
			}
		}
		keys := make([]rune, 0, len(n.children))
		for r := range n.children {
			keys = append(keys, r)
		}
		slices.Sort(keys)
		for _, r := range keys {
			buf = append(buf, r)
			ok := walk(n.children[r])
			buf = buf[:len(buf)-1]
			if !ok {
				return false
			}
		}
		return true
	}
	walk(n)
	return out
}

func (t *Trie[V]) Longest(s string) (string, bool) {
	n := t.root
	best, found := 0, false
	if n.terminal {
		found = true
	}
	for i, r := range s {
		n = n.children[r]
		if n == nil {
			break
		}
		if n.terminal {
			best, found = i+len(string(r)), true
		}
	}
	if !found {
		return "", false
	}
	return s[:best], true
}

func (t *Trie[V]) Nodes() int {
	var count func(n *node[V]) int
	count = func(n *node[V]) int {
		c := 1
		for _, ch := range n.children {
			c += count(ch)
		}
		return c
	}
	return count(t.root)
}
