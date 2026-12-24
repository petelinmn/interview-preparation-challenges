package todo

import (
	"errors"
	"sync"
)

// Todo — задача списка дел.
type Todo struct {
	ID    int    `json:"id"`
	Title string `json:"title"`
	Done  bool   `json:"done"`
}

// Store — потокобезопасное хранилище задач в памяти.
// Нулевое значение непригодно: создавай через NewStore.
type Store struct {
	mu     sync.Mutex
	todos  map[int]Todo
	nextID int
}

var (
	// ErrNotFound — задачи с таким id нет.
	ErrNotFound = errors.New("not found")
	// ErrEmptyTitle — заголовок пуст.
	ErrEmptyTitle = errors.New("title is required")
)
