//go:build solution

package mapsx

import (
	"maps"
	"slices"
	"unicode/utf8"
)

func WordCount(words []string) map[string]int {
	counts := make(map[string]int)
	for _, w := range words {
		counts[w]++ // отсутствующий ключ читается как 0
	}
	return counts
}

func Invert(m map[string]int) map[int][]string {
	out := make(map[int][]string)
	for k, v := range m {
		out[v] = append(out[v], k)
	}
	for _, keys := range out {
		slices.Sort(keys) // порядок обхода карты случайный, поэтому сортируем
	}
	return out
}

func SortedKeys(m map[string]int) []string {
	keys := slices.Sorted(maps.Keys(m))
	if keys == nil {
		return []string{}
	}
	return keys
}

func GroupByLen(words []string) map[int][]string {
	out := make(map[int][]string)
	for _, w := range words {
		n := utf8.RuneCountInString(w)
		out[n] = append(out[n], w)
	}
	return out
}

// Разбор. Читать из nil-карты можно, поэтому отдельная проверка на nil не
// нужна: range по nil-карте просто не выполняет итераций.
func Merge(a, b map[string]int) map[string]int {
	out := make(map[string]int, len(a)+len(b))
	for k, v := range a {
		out[k] += v
	}
	for k, v := range b {
		out[k] += v
	}
	return out
}

func HasAll(m map[string]int, keys ...string) bool {
	for _, k := range keys {
		if _, ok := m[k]; !ok {
			return false
		}
	}
	return true
}
