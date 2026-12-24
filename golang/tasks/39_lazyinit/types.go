package lazyinit

import (
	"errors"
	"sync"
	"time"
)

// ErrInitPanicked — init запаниковал; ожидающие получают эту ошибку.
var ErrInitPanicked = errors.New("lazyinit: init panicked")

type flight[T any] struct {
	done chan struct{}
	val  T
	err  error
}

// Lazy — потокобезопасное ленивое значение с повтором после ошибки.
type Lazy[T any] struct {
	mu     sync.Mutex
	init   func() (T, error)
	done   bool
	val    T
	flight *flight[T]
}

// TTLValue — ленивое значение с ограниченным временем жизни.
type TTLValue[T any] struct {
	l       *Lazy[T]
	mu      sync.Mutex
	ttl     time.Duration
	expires time.Time
	lastErr error
	has     bool
	cur     T
}
