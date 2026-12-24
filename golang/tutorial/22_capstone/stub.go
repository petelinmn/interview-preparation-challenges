//go:build !solution

package todo

import "net/http"

// ============================================================================
// Урок 22: мини-проект. Сервис TODO
// ============================================================================
//
// Полное описание API: LESSON.md. Проверка:
//   go test ./tutorial/22_capstone
//   go test -tags solution ./tutorial/22_capstone   (против решения)
//
// ============================================================================

// NewStore создаёт пустое хранилище; первый выданный id равен 1.
func NewStore() *Store {
	panic("not implemented")
}

// Add создаёт задачу с заданным заголовком (пробелы по краям обрезаются).
// Пустой заголовок после обрезки — ErrEmptyTitle. Новая задача не выполнена.
func (s *Store) Add(title string) (Todo, error) {
	panic("not implemented")
}

// Get возвращает задачу или ErrNotFound.
func (s *Store) Get(id int) (Todo, error) {
	panic("not implemented")
}

// List возвращает все задачи по возрастанию id. Результат не nil.
func (s *Store) List() []Todo {
	panic("not implemented")
}

// SetDone выставляет признак выполнения и возвращает обновлённую задачу
// или ErrNotFound.
func (s *Store) SetDone(id int, done bool) (Todo, error) {
	panic("not implemented")
}

// Delete удаляет задачу или возвращает ErrNotFound.
func (s *Store) Delete(id int) error {
	panic("not implemented")
}

// NewHandler возвращает HTTP-обработчик API (таблица маршрутов и ошибок
// в LESSON.md) над хранилищем s.
func NewHandler(s *Store) http.Handler {
	panic("not implemented")
}
