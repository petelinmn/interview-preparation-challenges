package generics

// Set — множество значений сравнимого типа.
type Set[T comparable] struct {
	items map[T]struct{}
}
