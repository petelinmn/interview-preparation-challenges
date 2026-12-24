package ttlcache

import (
	"sync"
	"time"
)

type entry[V any] struct {
	value     V
	expiresAt time.Time // нулевое значение — запись не истекает
}

type call[V any] struct {
	done  chan struct{}
	value V
	err   error
}

// Cache — потокобезопасный кэш с TTL.
type Cache[K comparable, V any] struct {
	mu       sync.Mutex
	ttl      time.Duration
	maxSize  int
	items    map[K]entry[V]
	inflight map[K]*call[V]
}
