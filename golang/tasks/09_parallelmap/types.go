package parallelmap

import "fmt"

// PanicError — паника внутри fn, превращённая в ошибку.
type PanicError struct {
	Value any
}

func (e *PanicError) Error() string {
	return fmt.Sprintf("panic in worker: %v", e.Value)
}
