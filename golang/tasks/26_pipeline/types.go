package pipeline

// Result — результат обработки одного элемента.
type Result[T any] struct {
	Value T
	Err   error
	Index int
}
