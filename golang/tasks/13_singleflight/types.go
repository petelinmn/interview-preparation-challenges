package singleflight

import "fmt"

// PanicError — паника внутри fn, переданная всем ожидающим как ошибка.
type PanicError struct {
	Value any
}

func (e *PanicError) Error() string {
	return fmt.Sprintf("panic in singleflight call: %v", e.Value)
}
