//go:build solution

package safe

import (
	"errors"
	"fmt"
	"io"
)

// Разбор. recover() работает только в отложенной функции. Результат err
// именованный, поэтому defer может записать в него ошибку после паники.
// Если значение паники — error, оборачиваем его через %w.
func Safe(f func()) (err error) {
	defer func() {
		r := recover()
		if r == nil {
			return
		}
		if e, ok := r.(error); ok {
			err = fmt.Errorf("panic: %w", e)
			return
		}
		err = fmt.Errorf("panic: %v", r)
	}()
	f()
	return nil
}

func RunAll(fs []func()) []error {
	errs := make([]error, len(fs))
	for i, f := range fs {
		errs[i] = Safe(f)
	}
	return errs
}

// Разбор. Закрываем с конца к началу, как отработали бы defer; ошибки
// копим и объединяем. errors.Join(nil...) вернёт nil.
func CloseAll(closers ...io.Closer) error {
	var errs []error
	for i := len(closers) - 1; i >= 0; i-- {
		if err := closers[i].Close(); err != nil {
			errs = append(errs, err)
		}
	}
	return errors.Join(errs...)
}

func MustPositive(n int) int {
	if n <= 0 {
		panic(fmt.Errorf("not positive: %d", n))
	}
	return n
}
