package semaphore

import (
	"container/list"
	"errors"
	"sync"
)

var (
	// ErrTooLarge — запрос больше ёмкости семафора.
	ErrTooLarge = errors.New("semaphore: request exceeds capacity")
	// ErrInvalid — неположительный вес.
	ErrInvalid = errors.New("semaphore: invalid weight")
)

type waiter struct {
	n     int64
	ready chan struct{}
}

// Weighted — взвешенный семафор.
type Weighted struct {
	mu      sync.Mutex
	size    int64
	cur     int64
	waiters list.List // *waiter
}
