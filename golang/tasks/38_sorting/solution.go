//go:build solution

package sorting

import (
	"cmp"
	"slices"
	"sort"
)

// ============================================================================
// РЕШЕНИЕ задачи 38. Не подглядывай, пока не попробуешь сам :)
// ============================================================================
//
// Вопросы интервьюеру: устойчивость, локаль (collation), объём данных,
// допустимы ли аллокации.
//
// Разбор.
//   - slices.SortStableFunc + cmp.Or: cmp.Or возвращает первый ненулевой
//     результат сравнения — компактная запись многоключевой сортировки.
//     Убывание — меняем аргументы местами.
//   - Копия входа: slices.Clone, иначе вызывающий неожиданно получит
//     перестановку своего среза (сортировка работает на месте).
//   - Порядок обхода map в Go случаен (намеренно): любой вывод, зависящий от
//     него, недетерминирован. Выход — собрать ключи (slices.Sorted(maps.Keys)).
//   - InsertSorted: slices.BinarySearch находит ПЕРВУЮ позицию >= x; чтобы
//     дубликаты шли после равных, ищем первую позицию > x
//     (BinarySearchFunc с cmp != 0 → -1/1). Создаём новый срез: append в
//     середину входного мог бы «затереть» общий массив у вызывающего.
//   - DedupSorted на месте: два указателя; хвост зануляем через clear —
//     иначе в базовом массиве остаются живые ссылки (утечка для указателей).
//     (Стандартный slices.Compact делает то же самое с Go 1.22.)
//   - MergeSorted: два индекса, при равенстве берём из a — устойчивость.
//   - Естественный порядок: разбираем строку на куски «цифры/не цифры»,
//     числа сравниваем по значению без ведущих нулей (по длине, затем
//     лексикографически — без переполнения на длинных числах).
//
// Что обычно спрашивают дальше:
//   - Сложность sort.Slice (pdqsort), поиск k-го элемента (quickselect),
//     внешняя сортировка.
// ============================================================================

func SortEmployees(es []Employee) []Employee {
	out := slices.Clone(es)
	slices.SortStableFunc(out, func(a, b Employee) int {
		return cmp.Or(
			cmp.Compare(a.Dept, b.Dept),
			cmp.Compare(b.Salary, a.Salary),
			cmp.Compare(a.Name, b.Name),
		)
	})
	return out
}

func TopPaid(es []Employee, n int) map[string][]string {
	res := map[string][]string{}
	if n <= 0 {
		return res
	}
	for _, e := range SortEmployees(es) {
		if len(res[e.Dept]) < n {
			res[e.Dept] = append(res[e.Dept], e.Name)
		}
	}
	return res
}

func SortedKeys[K cmp.Ordered, V any](m map[K]V) []K {
	keys := make([]K, 0, len(m))
	for k := range m {
		keys = append(keys, k)
	}
	slices.Sort(keys)
	return keys
}

func CountSorted(words []string) []Pair {
	counts := map[string]int{}
	for _, w := range words {
		counts[w]++
	}
	out := make([]Pair, 0, len(counts))
	for w, c := range counts {
		out = append(out, Pair{w, c})
	}
	sort.Slice(out, func(i, j int) bool {
		if out[i].Count != out[j].Count {
			return out[i].Count > out[j].Count
		}
		return out[i].Word < out[j].Word
	})
	return out
}

func InsertSorted[T cmp.Ordered](s []T, x T) []T {
	i, _ := slices.BinarySearchFunc(s, x, func(e, target T) int {
		if cmp.Compare(e, target) <= 0 {
			return -1
		}
		return 1
	})
	out := make([]T, 0, len(s)+1)
	out = append(out, s[:i]...)
	out = append(out, x)
	return append(out, s[i:]...)
}

func DedupSorted[T comparable](s []T) []T {
	if len(s) == 0 {
		return s
	}
	w := 1
	for r := 1; r < len(s); r++ {
		if s[r] != s[w-1] {
			s[w] = s[r]
			w++
		}
	}
	clear(s[w:])
	return s[:w]
}

func MergeSorted[T cmp.Ordered](a, b []T) []T {
	out := make([]T, 0, len(a)+len(b))
	i, j := 0, 0
	for i < len(a) && j < len(b) {
		if b[j] < a[i] {
			out = append(out, b[j])
			j++
		} else {
			out = append(out, a[i])
			i++
		}
	}
	out = append(out, a[i:]...)
	return append(out, b[j:]...)
}

func isDigit(c byte) bool { return c >= '0' && c <= '9' }

func NaturalLess(a, b string) bool {
	i, j := 0, 0
	for i < len(a) && j < len(b) {
		if isDigit(a[i]) && isDigit(b[j]) {
			si := i
			for i < len(a) && isDigit(a[i]) {
				i++
			}
			sj := j
			for j < len(b) && isDigit(b[j]) {
				j++
			}
			na, nb := trimZeros(a[si:i]), trimZeros(b[sj:j])
			if len(na) != len(nb) {
				return len(na) < len(nb)
			}
			if na != nb {
				return na < nb
			}
			if i-si != j-sj {
				return i-si < j-sj // "a1" < "a01"
			}
			continue
		}
		if a[i] != b[j] {
			return a[i] < b[j]
		}
		i++
		j++
	}
	return len(a)-i < len(b)-j
}

func trimZeros(s string) string {
	for len(s) > 1 && s[0] == '0' {
		s = s[1:]
	}
	return s
}
