//go:build !solution

package iterators

import "iter"

// ============================================================================
// Урок 21: итераторы. Упражнения
// ============================================================================
//
// Проверка: go test ./tutorial/21_iterators
//           go test -tags solution ./tutorial/21_iterators   (против решения)
//
// ============================================================================

// Count возвращает итератор по числам 0, 1, ..., n-1. Для n <= 0 пуст.
// Когда потребитель останавливается (break), итератор прекращает работу.
func Count(n int) iter.Seq[int] {
	panic("not implemented")
}

// Fib возвращает бесконечный итератор чисел Фибоначчи: 0, 1, 1, 2, 3, 5, ...
// Конец ему кладёт потребитель (break или Take).
func Fib() iter.Seq[int] {
	panic("not implemented")
}

// FilterSeq пропускает только значения, для которых keep вернул true.
// Ленив: вызывает keep по мере запроса значений.
func FilterSeq[T any](seq iter.Seq[T], keep func(T) bool) iter.Seq[T] {
	panic("not implemented")
}

// MapSeq применяет f к каждому значению. Ленив.
func MapSeq[T, U any](seq iter.Seq[T], f func(T) U) iter.Seq[U] {
	panic("not implemented")
}

// TakeSeq отдаёт не больше n первых значений и после n-го НЕ запрашивает
// у seq следующее (важно для бесконечных или дорогих источников).
// n <= 0 — пустой итератор, seq при этом вообще не запускается.
func TakeSeq[T any](seq iter.Seq[T], n int) iter.Seq[T] {
	panic("not implemented")
}

// ToSlice собирает значения итератора в срез (пустой не-nil для пустого
// итератора). Напиши сам, без slices.Collect: так понятнее, как работает range.
func ToSlice[T any](seq iter.Seq[T]) []T {
	panic("not implemented")
}

// Zip возвращает итератор пар (a[i], b[i]) до конца более короткого среза.
func Zip[A, B any](a []A, b []B) iter.Seq2[A, B] {
	panic("not implemented")
}
