package safe

import (
	"errors"
	"strings"
	"testing"
)

var errBoom = errors.New("boom")

func TestSafe(t *testing.T) {
	if err := Safe(func() {}); err != nil {
		t.Fatalf("no panic: err = %v", err)
	}

	err := Safe(func() { panic("oops") })
	if err == nil || err.Error() != "panic: oops" {
		t.Fatalf("string panic: err = %v", err)
	}

	err = Safe(func() { panic(errBoom) })
	if !errors.Is(err, errBoom) || err.Error() != "panic: boom" {
		t.Fatalf("error panic: err = %v", err)
	}

	err = Safe(func() {
		var m map[string]int
		m["a"] = 1 // паника рантайма
	})
	if err == nil || !strings.Contains(err.Error(), "nil map") {
		t.Fatalf("runtime panic: err = %v", err)
	}

	zero := 0
	err = Safe(func() { _ = 10 / zero })
	if err == nil || !strings.Contains(err.Error(), "divide by zero") {
		t.Fatalf("divide by zero: err = %v", err)
	}
}

func TestRunAll(t *testing.T) {
	ran := 0
	errs := RunAll([]func(){
		func() { ran++ },
		func() { panic("second") },
		func() { ran++ },
	})
	if len(errs) != 3 || errs[0] != nil || errs[2] != nil || errs[1] == nil || ran != 2 {
		t.Fatalf("errs = %v, ran = %d", errs, ran)
	}
	if got := RunAll(nil); len(got) != 0 {
		t.Fatalf("nil input: %v", got)
	}
}

type fakeCloser struct {
	name string
	err  error
	log  *[]string
}

func (c fakeCloser) Close() error {
	*c.log = append(*c.log, c.name)
	return c.err
}

func TestCloseAll(t *testing.T) {
	var log []string
	errA, errC := errors.New("a failed"), errors.New("c failed")
	err := CloseAll(
		fakeCloser{"a", errA, &log},
		fakeCloser{"b", nil, &log},
		fakeCloser{"c", errC, &log},
	)
	if strings.Join(log, ",") != "c,b,a" {
		t.Fatalf("close order = %v, want c,b,a", log)
	}
	if !errors.Is(err, errA) || !errors.Is(err, errC) {
		t.Fatalf("err = %v, must contain both errors", err)
	}

	log = nil
	if err := CloseAll(fakeCloser{"x", nil, &log}); err != nil {
		t.Fatalf("no errors: err = %v", err)
	}
	if err := CloseAll(); err != nil {
		t.Fatalf("no closers: err = %v", err)
	}
}

func TestMustPositive(t *testing.T) {
	if MustPositive(5) != 5 {
		t.Fatal("MustPositive(5) != 5")
	}
	for _, n := range []int{0, -3} {
		err := Safe(func() { MustPositive(n) })
		if err == nil || !strings.Contains(err.Error(), "not positive") {
			t.Fatalf("MustPositive(%d): err = %v", n, err)
		}
	}
}
