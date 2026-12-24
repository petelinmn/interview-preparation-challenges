//go:build solution

package generics

import "slices"

// ============================================================================
// РЕШЕНИЕ задачи 7. Не подглядывай, пока не попробуешь сам :)
// ============================================================================
//
// Вопросы интервьюеру:
//   - Потокобезопасность: Set с мьютексом — отдельный тип, у обычного
//     множества нет смысла платить за блокировку.
//   - Нужен ли порядок вставки? Тогда карта + срез.
//
// Разбор.
//   - comparable разрешает ==, а значит и использование как ключа карты.
//     any такого не позволяет, поэтому map[T]struct{} с T any не
//     скомпилируется.
//   - Методы Go не могут иметь свои параметры типа, поэтому Map (T -> R)
//     обязана быть функцией, а не методом Set[T].
//   - Нулевое значение: Has и Len на nil-карте работают (чтение из nil-карты
//     безопасно), Add создаёт карту лениво. Записать в nil-карту нельзя —
//     получили бы панику.
//   - Union/Intersect/Difference строят новое множество, а не меняют
//     получателя: иначе s.Union(t) тихо портил бы s.
//   - Sorted принимает less-функцию, потому что для произвольного T порядка
//     нет. cmp.Ordered подошёл бы только для чисел и строк.
//   - Пустой результат делаем make(..., 0), а не nil, чтобы вызывающий не
//     путался между nil и пустым срезом (например, при JSON-кодировании nil
//     даёт null, а пустой срез — []).
//
// Что обычно спрашивают дальше:
//   - Как ограничить T числовыми типами (constraints, ~int)?
//   - Реализуйте Reduce и Keys для карты.
// ============================================================================

func NewSet[T comparable](items ...T) *Set[T] {
	s := &Set[T]{items: make(map[T]struct{}, len(items))}
	for _, v := range items {
		s.items[v] = struct{}{}
	}
	return s
}

func (s *Set[T]) Add(v T) {
	if s.items == nil {
		s.items = make(map[T]struct{})
	}
	s.items[v] = struct{}{}
}

func (s *Set[T]) Remove(v T) {
	delete(s.items, v)
}

func (s *Set[T]) Has(v T) bool {
	_, ok := s.items[v]
	return ok
}

func (s *Set[T]) Len() int {
	return len(s.items)
}

func (s *Set[T]) Union(other *Set[T]) *Set[T] {
	out := NewSet[T]()
	for v := range s.items {
		out.Add(v)
	}
	for v := range other.items {
		out.Add(v)
	}
	return out
}

func (s *Set[T]) Intersect(other *Set[T]) *Set[T] {
	out := NewSet[T]()
	for v := range s.items {
		if other.Has(v) {
			out.Add(v)
		}
	}
	return out
}

func (s *Set[T]) Difference(other *Set[T]) *Set[T] {
	out := NewSet[T]()
	for v := range s.items {
		if !other.Has(v) {
			out.Add(v)
		}
	}
	return out
}

func (s *Set[T]) Sorted(less func(a, b T) bool) []T {
	out := make([]T, 0, len(s.items))
	for v := range s.items {
		out = append(out, v)
	}
	slices.SortFunc(out, func(a, b T) int {
		switch {
		case less(a, b):
			return -1
		case less(b, a):
			return 1
		default:
			return 0
		}
	})
	return out
}

func Map[T, R any](s []T, f func(T) R) []R {
	out := make([]R, 0, len(s))
	for _, v := range s {
		out = append(out, f(v))
	}
	return out
}

func Filter[T any](s []T, keep func(T) bool) []T {
	out := make([]T, 0, len(s))
	for _, v := range s {
		if keep(v) {
			out = append(out, v)
		}
	}
	return out
}

func GroupBy[T any, K comparable](s []T, key func(T) K) map[K][]T {
	out := make(map[K][]T)
	for _, v := range s {
		k := key(v)
		out[k] = append(out[k], v)
	}
	return out
}
