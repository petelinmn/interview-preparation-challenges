package circuitbreaker

import (
	"errors"
	"sync"
	"time"
)

type State int

const (
	Closed State = iota
	Open
	HalfOpen
)

func (s State) String() string {
	switch s {
	case Closed:
		return "closed"
	case Open:
		return "open"
	default:
		return "half-open"
	}
}

var (
	ErrOpen          = errors.New("circuit breaker is open")
	ErrTooManyProbes = errors.New("too many probe requests")
)

// Config — настройки предохранителя.
type Config struct {
	Threshold   int
	Cooldown    time.Duration
	HalfOpenMax int
	IsFailure   func(error) bool
}

// Breaker — потокобезопасный предохранитель.
type Breaker struct {
	mu       sync.Mutex
	cfg      Config
	state    State
	failures int
	openedAt time.Time
	probes   int
}
