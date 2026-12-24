package jsonapi

import (
	"sort"
	"sync"
)

// Task — задача.
type Task struct {
	ID    int    `json:"id"`
	Title string `json:"title"`
	Done  bool   `json:"done"`
}

// Store — хранилище задач.
type Store interface {
	Create(title string) Task
	Get(id int) (Task, bool)
	List() []Task
	Update(id int, title *string, done *bool) (Task, bool)
	Delete(id int) bool
}

// MemStore — хранилище в памяти (для тестов и примеров).
type MemStore struct {
	mu    sync.Mutex
	next  int
	tasks map[int]Task
}

func NewMemStore() *MemStore {
	return &MemStore{next: 1, tasks: map[int]Task{}}
}

func (s *MemStore) Create(title string) Task {
	s.mu.Lock()
	defer s.mu.Unlock()
	t := Task{ID: s.next, Title: title}
	s.tasks[t.ID] = t
	s.next++
	return t
}

func (s *MemStore) Get(id int) (Task, bool) {
	s.mu.Lock()
	defer s.mu.Unlock()
	t, ok := s.tasks[id]
	return t, ok
}

func (s *MemStore) List() []Task {
	s.mu.Lock()
	defer s.mu.Unlock()
	out := make([]Task, 0, len(s.tasks))
	for _, t := range s.tasks {
		out = append(out, t)
	}
	sort.Slice(out, func(i, j int) bool { return out[i].ID < out[j].ID })
	return out
}

func (s *MemStore) Update(id int, title *string, done *bool) (Task, bool) {
	s.mu.Lock()
	defer s.mu.Unlock()
	t, ok := s.tasks[id]
	if !ok {
		return Task{}, false
	}
	if title != nil {
		t.Title = *title
	}
	if done != nil {
		t.Done = *done
	}
	s.tasks[id] = t
	return t, true
}

func (s *MemStore) Delete(id int) bool {
	s.mu.Lock()
	defer s.mu.Unlock()
	_, ok := s.tasks[id]
	delete(s.tasks, id)
	return ok
}
