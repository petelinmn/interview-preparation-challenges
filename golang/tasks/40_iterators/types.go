package iterators

// Ring — кольцевой буфер фиксированной ёмкости.
type Ring[T any] struct {
	buf   []T
	head  int // индекс самого старого элемента
	count int
}
