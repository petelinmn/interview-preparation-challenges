package jsonlesson

import "errors"

// User — пользователь API.
type User struct {
	ID       int      `json:"id"`
	Name     string   `json:"name"`
	Email    string   `json:"email,omitempty"`
	Tags     []string `json:"tags,omitempty"`
	Password string   `json:"-"` // никогда не попадает в JSON
}

// Cents — сумма в копейках; в JSON выглядит как десятичное число рублей: 1234 <-> 12.34.
type Cents int

// Order — заказ с суммой.
type Order struct {
	ID    int   `json:"id"`
	Total Cents `json:"total"`
}

// ErrTrailingData возвращает DecodeUser, если после JSON-значения есть лишние данные.
var ErrTrailingData = errors.New("unexpected data after JSON value")
