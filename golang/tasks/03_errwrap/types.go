package errwrap

import (
	"context"
	"errors"
)

// ErrNotFound — «такой записи нет».
var ErrNotFound = errors.New("not found")

// ValidationError — данные не прошли проверку.
type ValidationError struct {
	Field  string
	Reason string
}

func (e *ValidationError) Error() string {
	return "invalid " + e.Field + ": " + e.Reason
}

// User — запись пользователя.
type User struct {
	ID    int
	Name  string
	Email string
}

// Repo — хранилище пользователей.
type Repo interface {
	Get(ctx context.Context, id int) (User, error)
}
