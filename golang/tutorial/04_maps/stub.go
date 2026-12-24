//go:build !solution

package mapsx

// ============================================================================
// Урок 4: карты. Упражнения
// ============================================================================
//
// Проверка: go test ./tutorial/04_maps
//           go test -tags solution ./tutorial/04_maps   (против решения)
//
// ============================================================================

// WordCount считает, сколько раз каждое слово встречается в words.
// Для пустого или nil-среза возвращает пустую (не nil) карту.
func WordCount(words []string) map[string]int {
	panic("not implemented")
}

// Invert меняет ключи и значения местами: для каждого значения возвращает
// отсортированный по возрастанию список ключей, у которых оно было.
// Invert({"a":1,"b":2,"c":1}) -> {1: ["a","c"], 2: ["b"]}.
//
// Подсказка: m[v] = append(m[v], k), затем slices.Sort для каждого списка.
func Invert(m map[string]int) map[int][]string {
	panic("not implemented")
}

// SortedKeys возвращает ключи карты по возрастанию. Для пустой карты —
// пустой (не nil) срез.
//
// Подсказка: maps.Keys и slices.Sorted (Go 1.23+) или цикл и slices.Sort.
func SortedKeys(m map[string]int) []string {
	panic("not implemented")
}

// GroupByLen группирует слова по длине в рунах, сохраняя порядок слов:
// GroupByLen(["go","c","rust","ab"]) -> {1:["c"], 2:["go","ab"], 4:["rust"]}.
//
// Подсказка: utf8.RuneCountInString.
func GroupByLen(words []string) map[int][]string {
	panic("not implemented")
}

// Merge возвращает новую карту, в которой значения одинаковых ключей
// суммируются. Исходные карты не изменяются; nil-карты допустимы.
func Merge(a, b map[string]int) map[string]int {
	panic("not implemented")
}

// HasAll сообщает, есть ли в карте все перечисленные ключи.
// Без ключей возвращает true.
func HasAll(m map[string]int, keys ...string) bool {
	panic("not implemented")
}
