package slidingwindow

import (
	"sync"
	"time"
)

type bucket struct {
	id    int64 // абсолютный номер корзины
	count int
}

// Counter — счётчик событий в скользящем окне.
type Counter struct {
	mu      sync.Mutex
	window  time.Duration
	width   time.Duration
	buckets []bucket
}

// Limiter — ограничитель на основе Counter.
type Limiter struct {
	mu    sync.Mutex
	limit int
	c     *Counter
}
