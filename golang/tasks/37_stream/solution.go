//go:build solution

package stream

import (
	"container/heap"
	"math"
	"slices"
)

// ============================================================================
// РЕШЕНИЕ задачи 37. Не подглядывай, пока не попробуешь сам :)
// ============================================================================
//
// Вопросы интервьюеру: точная или приближённая медиана, окно или весь поток,
// объём (t-digest, GK-sketch для миллиардов), нужна ли конкурентность.
//
// Разбор.
//   - Медиана на двух кучах: low (max-heap) хранит нижнюю половину, high
//     (min-heap) — верхнюю; корни — два средних элемента. Инвариант:
//     len(low) == len(high) или len(low) == len(high)+1. Вставка: кладём в
//     нужную кучу по сравнению с корнем low, затем перебрасываем корень, если
//     размеры разошлись больше чем на 1. Добавление O(log n), чтение O(1).
//   - Топ-K: держим МИНИМАЛЬНУЮ кучу размера k. Новый элемент больше корня —
//     заменяем корень и heap.Fix. Куча мала (k), поэтому O(log k), а не
//     O(log n); память O(k). Большая куча хранила бы весь поток.
//   - Скользящее среднее: кольцевой буфер + текущая сумма: добавление O(1).
//     При вычитании старых значений в float накапливается погрешность;
//     периодический пересчёт суммы (раз в size добавлений) её обнуляет.
//   - NaN сломал бы порядок кучи (сравнения всегда false) — отфильтровываем.
//   - container/heap требует Push/Pop через any; Pop убирает ПОСЛЕДНИЙ
//     элемент — перестановку делает сам heap.Pop.
//
// Что обычно спрашивают дальше:
//   - t-digest, count-min sketch, HyperLogLog, reservoir sampling.
// ============================================================================

func NewMedian() *Median {
	return &Median{
		low:  &floatHeap{less: func(a, b float64) bool { return a > b }},
		high: &floatHeap{less: func(a, b float64) bool { return a < b }},
	}
}

func (m *Median) Add(x float64) {
	if math.IsNaN(x) {
		return
	}
	if m.low.Len() == 0 || x <= m.low.data[0] {
		heap.Push(m.low, x)
	} else {
		heap.Push(m.high, x)
	}
	if m.low.Len() > m.high.Len()+1 {
		heap.Push(m.high, heap.Pop(m.low))
	} else if m.high.Len() > m.low.Len() {
		heap.Push(m.low, heap.Pop(m.high))
	}
}

func (m *Median) Value() (float64, bool) {
	if m.low.Len() == 0 {
		return 0, false
	}
	if m.low.Len() > m.high.Len() {
		return m.low.data[0], true
	}
	return (m.low.data[0] + m.high.data[0]) / 2, true
}

func NewTopK[T any](k int, less func(a, b T) bool) *TopK[T] {
	return &TopK[T]{k: k, less: less, h: &genericHeap[T]{less: less}}
}

func (t *TopK[T]) Add(x T) {
	if t.k <= 0 {
		return
	}
	if t.h.Len() < t.k {
		heap.Push(t.h, x)
		return
	}
	if t.less(t.h.data[0], x) {
		t.h.data[0] = x
		heap.Fix(t.h, 0)
	}
}

func (t *TopK[T]) Items() []T {
	out := slices.Clone(t.h.data)
	slices.SortStableFunc(out, func(a, b T) int {
		switch {
		case t.less(a, b):
			return 1
		case t.less(b, a):
			return -1
		}
		return 0
	})
	return out
}

func NewWindowAvg(size int) *WindowAvg {
	if size < 1 {
		size = 1
	}
	return &WindowAvg{buf: make([]float64, size)}
}

func (w *WindowAvg) Add(x float64) float64 {
	if w.count == len(w.buf) {
		w.sum -= w.buf[w.next]
	} else {
		w.count++
	}
	w.buf[w.next] = x
	w.sum += x
	w.next = (w.next + 1) % len(w.buf)
	w.adds++
	if w.adds%len(w.buf) == 0 {
		w.sum = 0
		for i := 0; i < w.count; i++ {
			w.sum += w.buf[i]
		}
	}
	return w.sum / float64(w.count)
}
