//go:build !solution

package generics

import "cmp"

// ============================================================================
// Урок 11: дженерики. Упражнения
// ============================================================================
//
// Проверка: go test ./tutorial/11_generics
//           go test -tags solution ./tutorial/11_generics   (против решения)
//
// ============================================================================

// Map применяет f к каждому элементу. Результат не nil, длина как у xs.
func Map[T, U any](xs []T, f func(T) U) []U {
	panic("not implemented")
}

// Filter оставляет элементы, для которых keep вернул true. Результат не nil.
func Filter[T any](xs []T, keep func(T) bool) []T {
	panic("not implemented")
}

// Reduce сворачивает xs слева направо: acc = f(acc, x). Для пустого среза
// возвращает init.
func Reduce[T, A any](xs []T, init A, f func(A, T) A) A {
	panic("not implemented")
}

// Max возвращает наибольший аргумент и true; без аргументов — нулевое
// значение и false. Работает для любых упорядочиваемых типов
// (числа, строки).
func Max[T cmp.Ordered](vals ...T) (T, bool) {
	panic("not implemented")
}

// SortedKeys возвращает ключи карты по возрастанию. Для пустой карты —
// пустой не-nil срез.
func SortedKeys[K cmp.Ordered, V any](m map[K]V) []K {
	panic("not implemented")
}

// ToPairs превращает карту в пары, отсортированные по ключу.
func ToPairs[K cmp.Ordered, V any](m map[K]V) []Pair[K, V] {
	panic("not implemented")
}

// Ptr возвращает указатель на копию v: Ptr(5) -> *int. Удобно для
// необязательных полей структур.
func Ptr[T any](v T) *T {
	panic("not implemented")
}

// Push кладёт значение на вершину стека.
func (s *Stack[T]) Push(v T) {
	panic("not implemented")
}

// Pop снимает значение с вершины; для пустого стека — нулевое значение и false.
func (s *Stack[T]) Pop() (T, bool) {
	panic("not implemented")
}

// Peek возвращает вершину, не снимая её; для пустого стека — нулевое значение и false.
func (s *Stack[T]) Peek() (T, bool) {
	panic("not implemented")
}

// Len возвращает число элементов.
func (s *Stack[T]) Len() int {
	panic("not implemented")
}
