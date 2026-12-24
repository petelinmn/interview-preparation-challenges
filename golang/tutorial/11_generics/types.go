package generics

// Stack — стек значений любого типа. Нулевое значение — пустой стек.
type Stack[T any] struct {
	items []T
}

// Pair — пара ключ-значение.
type Pair[K comparable, V any] struct {
	Key K
	Val V
}
