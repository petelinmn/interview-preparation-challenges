package structs

import "errors"

// Stack — стек целых чисел. Нулевое значение — готовый пустой стек.
type Stack struct {
	items []int
}

// Person — человек.
type Person struct {
	Name string
}

// Employee встраивает Person: поле Name и поля Person продвигаются в Employee.
type Employee struct {
	Person
	Salary int
}

// Account — банковский счёт; поля неэкспортируемые.
type Account struct {
	owner   string
	balance int
}

// Rect — прямоугольник.
type Rect struct {
	W, H float64
}

var (
	// ErrInvalidAmount — сумма операции не положительна.
	ErrInvalidAmount = errors.New("invalid amount")
	// ErrInsufficientFunds — на счёте не хватает денег.
	ErrInsufficientFunds = errors.New("insufficient funds")
)
