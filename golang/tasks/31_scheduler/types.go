package scheduler

import (
	"sync"
	"time"
)

// ID — идентификатор задачи.
type ID int

type job struct {
	id       ID
	at       time.Time
	seq      uint64
	fn       func()
	interval time.Duration // > 0 для повторяющихся
	index    int
}

type jobHeap []*job

func (h jobHeap) Len() int { return len(h) }
func (h jobHeap) Less(i, j int) bool {
	if h[i].at.Equal(h[j].at) {
		return h[i].seq < h[j].seq
	}
	return h[i].at.Before(h[j].at)
}
func (h jobHeap) Swap(i, j int) {
	h[i], h[j] = h[j], h[i]
	h[i].index = i
	h[j].index = j
}
func (h *jobHeap) Push(x any) {
	j := x.(*job)
	j.index = len(*h)
	*h = append(*h, j)
}
func (h *jobHeap) Pop() any {
	old := *h
	n := len(old)
	j := old[n-1]
	old[n-1] = nil
	*h = old[:n-1]
	return j
}

// Scheduler — планировщик задач.
type Scheduler struct {
	mu     sync.Mutex
	heap   jobHeap
	byID   map[ID]*job
	nextID ID
	seq    uint64
	wake   chan struct{}
}
