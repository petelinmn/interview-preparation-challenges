package errgroup

import (
	"context"
	"fmt"
	"sync"
)

// PanicError — ошибка, в которую превращается паника внутри задачи.
type PanicError struct {
	Value any
}

func (p *PanicError) Error() string { return fmt.Sprintf("panic: %v", p.Value) }

// Group — группа горутин с общей ошибкой.
type Group struct {
	cancel  context.CancelFunc
	wg      sync.WaitGroup
	sem     chan struct{}
	errOnce sync.Once
	err     error
}
