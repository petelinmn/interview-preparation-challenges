package errorsx

import (
	"errors"
	"fmt"
	"strconv"
)

func Example_wrapAndUnwrap() {
	base := errors.New("disk full")
	err := fmt.Errorf("save report: %w", base)
	err = fmt.Errorf("handler: %w", err)

	fmt.Println(err)
	fmt.Println(errors.Is(err, base), err == base)
	fmt.Println(errors.Unwrap(err))
	// Output:
	// handler: save report: disk full
	// true false
	// save report: disk full
}

func Example_percentVBreaksChain() {
	base := errors.New("boom")
	withW := fmt.Errorf("ctx: %w", base)
	withV := fmt.Errorf("ctx: %v", base) // только текст
	fmt.Println(errors.Is(withW, base), errors.Is(withV, base))
	// Output: true false
}

func Example_stdlibErrors() {
	_, err := strconv.Atoi("12x")
	var numErr *strconv.NumError
	if errors.As(err, &numErr) {
		fmt.Println(numErr.Func, numErr.Num, numErr.Err)
	}
	fmt.Println(errors.Is(err, strconv.ErrSyntax))
	// Output:
	// Atoi 12x invalid syntax
	// true
}

func Example_join() {
	e1 := errors.New("first")
	e2 := errors.New("second")
	err := errors.Join(e1, e2)
	fmt.Println(errors.Is(err, e2))
	fmt.Println(errors.Join(nil, nil) == nil)
	// Output:
	// true
	// true
}

func Example_ifErrNotNilIdiom() {
	parse := func(s string) (int, error) {
		n, err := strconv.Atoi(s)
		if err != nil {
			return 0, fmt.Errorf("parse %q: %w", s, err)
		}
		return n * 2, nil
	}
	for _, s := range []string{"21", "x"} {
		if n, err := parse(s); err != nil {
			fmt.Println("error:", err)
		} else {
			fmt.Println("ok:", n)
		}
	}
	// Output:
	// ok: 42
	// error: parse "x": strconv.Atoi: parsing "x": invalid syntax
}
