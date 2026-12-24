package stream

// floatHeap — куча float64; less задаёт min- или max-порядок.
type floatHeap struct {
	data []float64
	less func(a, b float64) bool
}

func (h *floatHeap) Len() int           { return len(h.data) }
func (h *floatHeap) Less(i, j int) bool { return h.less(h.data[i], h.data[j]) }
func (h *floatHeap) Swap(i, j int)      { h.data[i], h.data[j] = h.data[j], h.data[i] }
func (h *floatHeap) Push(x any)         { h.data = append(h.data, x.(float64)) }
func (h *floatHeap) Pop() any {
	n := len(h.data)
	x := h.data[n-1]
	h.data = h.data[:n-1]
	return x
}

// Median — медиана потока на двух кучах.
type Median struct {
	low  *floatHeap // max-heap: нижняя половина
	high *floatHeap // min-heap: верхняя половина
}

// genericHeap — куча произвольных элементов.
type genericHeap[T any] struct {
	data []T
	less func(a, b T) bool
}

func (h *genericHeap[T]) Len() int           { return len(h.data) }
func (h *genericHeap[T]) Less(i, j int) bool { return h.less(h.data[i], h.data[j]) }
func (h *genericHeap[T]) Swap(i, j int)      { h.data[i], h.data[j] = h.data[j], h.data[i] }
func (h *genericHeap[T]) Push(x any)         { h.data = append(h.data, x.(T)) }
func (h *genericHeap[T]) Pop() any {
	n := len(h.data)
	x := h.data[n-1]
	h.data = h.data[:n-1]
	return x
}

// TopK — K наибольших элементов потока.
type TopK[T any] struct {
	k    int
	less func(a, b T) bool
	h    *genericHeap[T] // min-heap размера не больше k
}

// WindowAvg — скользящее среднее.
type WindowAvg struct {
	buf   []float64
	next  int
	count int
	sum   float64
	adds  int
}
