package basics

import "errors"

// Weekday — день недели; значения нумеруются iota, начиная с Monday = 0.
type Weekday int

const (
	Monday Weekday = iota
	Tuesday
	Wednesday
	Thursday
	Friday
	Saturday
	Sunday
)

// ErrDivideByZero возвращается из DivMod при нулевом делителе.
var ErrDivideByZero = errors.New("divide by zero")
