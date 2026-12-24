package debounce

import (
	"sync"
	"time"
)

// Debouncer откладывает вызов, пока события продолжают приходить.
type Debouncer struct {
	mu      sync.Mutex
	delay   time.Duration
	fn      func()
	timer   *time.Timer
	pending bool
	stopped bool
}

// Throttler пропускает не чаще одного вызова за interval.
type Throttler struct {
	mu       sync.Mutex
	interval time.Duration
	fn       func()
	last     time.Time
	called   bool
	timer    *time.Timer
}

// Batcher собирает элементы в партии.
type Batcher[T any] struct {
	mu     sync.Mutex
	delay  time.Duration
	max    int
	flush  func([]T)
	items  []T
	timer  *time.Timer
	closed bool
}
