//go:build solution

package iterators

import "iter"

// ============================================================================
// РЕШЕНИЕ задачи 40. Не подглядывай, пока не попробуешь сам :)
// ============================================================================
//
// Вопросы интервьюеру: потокобезопасность, что делать при изменении буфера во
// время обхода, нужен ли iter.Pull, допустимы ли аллокации.
//
// Разбор.
//   - iter.Seq[T] — это func(yield func(T) bool). Цикл for-range компилятор
//     превращает в вызов yield с телом цикла. Если тело сделало break, yield
//     вернёт false — и итератор ОБЯЗАН немедленно вернуться. Игнорирование
//     результата yield приводит к runtime panic.
//   - Ring: хранит срез фиксированной длины, head указывает на самый старый
//     элемент. Push при заполнении перезаписывает head и сдвигает его.
//     Итерация использует индекс (head+i)%cap — никаких копий.
//   - Адаптеры ленивы: Map/Filter оборачивают источник в новую функцию и
//     ничего не читают заранее. Take возвращается ДО запроса следующего
//     элемента — важно для бесконечных или дорогих источников (Fib, чтение
//     из сети).
//   - Chunk отдаёт новый срез на каждую партию: иначе вызывающий, сохранивший
//     партию, увидел бы её перезапись следующей.
//   - Zip: iter.Pull превращает push-итератор во «вытягиваемый» (next/stop) на
//     корутине. defer stop() обязателен: без него при раннем выходе из цикла
//     корутина навсегда остаётся приостановленной (утечка).
//   - Fib бесконечен: безопасно только вместе с Take или break.
//
// Что обычно спрашивают дальше:
//   - Пакеты slices/maps (slices.Values, maps.Keys), iter.Pull2, сравнение с
//     каналами (дешевле, без горутин и синхронизации).
// ============================================================================

func NewRing[T any](capacity int) *Ring[T] {
	if capacity < 1 {
		capacity = 1
	}
	return &Ring[T]{buf: make([]T, capacity)}
}

func (r *Ring[T]) Push(x T) {
	if r.count < len(r.buf) {
		r.buf[(r.head+r.count)%len(r.buf)] = x
		r.count++
		return
	}
	r.buf[r.head] = x
	r.head = (r.head + 1) % len(r.buf)
}

func (r *Ring[T]) Len() int { return r.count }

func (r *Ring[T]) All() iter.Seq[T] {
	return func(yield func(T) bool) {
		for i := 0; i < r.count; i++ {
			if !yield(r.buf[(r.head+i)%len(r.buf)]) {
				return
			}
		}
	}
}

func (r *Ring[T]) Backward() iter.Seq2[int, T] {
	return func(yield func(int, T) bool) {
		for i := 0; i < r.count; i++ {
			idx := (r.head + r.count - 1 - i) % len(r.buf)
			if !yield(i, r.buf[idx]) {
				return
			}
		}
	}
}

func Map[T, U any](seq iter.Seq[T], f func(T) U) iter.Seq[U] {
	return func(yield func(U) bool) {
		for v := range seq {
			if !yield(f(v)) {
				return
			}
		}
	}
}

func Filter[T any](seq iter.Seq[T], pred func(T) bool) iter.Seq[T] {
	return func(yield func(T) bool) {
		for v := range seq {
			if pred(v) && !yield(v) {
				return
			}
		}
	}
}

func Take[T any](seq iter.Seq[T], n int) iter.Seq[T] {
	return func(yield func(T) bool) {
		if n <= 0 {
			return
		}
		count := 0
		for v := range seq {
			if !yield(v) {
				return
			}
			count++
			if count >= n {
				return
			}
		}
	}
}

func Chunk[T any](seq iter.Seq[T], size int) iter.Seq[[]T] {
	if size < 1 {
		panic("size must be positive")
	}
	return func(yield func([]T) bool) {
		var cur []T
		for v := range seq {
			cur = append(cur, v)
			if len(cur) == size {
				if !yield(cur) {
					return
				}
				cur = nil
			}
		}
		if len(cur) > 0 {
			yield(cur)
		}
	}
}

func Zip[A, B any](a iter.Seq[A], b iter.Seq[B]) iter.Seq2[A, B] {
	return func(yield func(A, B) bool) {
		next, stop := iter.Pull(b)
		defer stop()
		for x := range a {
			y, ok := next()
			if !ok {
				return
			}
			if !yield(x, y) {
				return
			}
		}
	}
}

func Collect[T any](seq iter.Seq[T]) []T {
	out := []T{}
	for v := range seq {
		out = append(out, v)
	}
	return out
}

func Fib() iter.Seq[int] {
	return func(yield func(int) bool) {
		a, b := 0, 1
		for {
			if !yield(a) {
				return
			}
			a, b = b, a+b
		}
	}
}
