package syncx

import (
	"errors"
	"sync"
	"sync/atomic"
)

// SafeMap — потокобезопасная карта. Нулевое значение готово к использованию.
type SafeMap[K comparable, V any] struct {
	mu sync.RWMutex
	m  map[K]V
}

// Counter — потокобезопасный счётчик на atomic.
type Counter struct {
	n atomic.Int64
}

// Lazy вычисляет значение один раз при первом обращении.
type Lazy[T any] struct {
	once sync.Once
	f    func() T
	v    T
}

// Account — счёт, защищённый собственным мьютексом.
type Account struct {
	ID      int
	mu      sync.Mutex
	balance int
}

// ErrInsufficientFunds — на счёте не хватает денег.
var ErrInsufficientFunds = errors.New("insufficient funds")
