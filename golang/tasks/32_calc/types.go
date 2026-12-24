package calc

import "fmt"

// EvalError — ошибка разбора или вычисления с позицией в строке.
type EvalError struct {
	Pos int
	Msg string
}

func (e *EvalError) Error() string { return fmt.Sprintf("pos %d: %s", e.Pos, e.Msg) }
