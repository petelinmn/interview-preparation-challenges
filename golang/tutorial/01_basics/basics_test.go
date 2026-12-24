package basics

import (
	"errors"
	"reflect"
	"testing"
)

func TestMinMax(t *testing.T) {
	tests := []struct {
		name     string
		in       []int
		min, max int
		ok       bool
	}{
		{"nil", nil, 0, 0, false},
		{"empty", []int{}, 0, 0, false},
		{"single", []int{3}, 3, 3, true},
		{"mixed", []int{3, -1, 7, 2}, -1, 7, true},
		{"all negative", []int{-5, -9, -2}, -9, -2, true},
	}
	for _, tt := range tests {
		t.Run(tt.name, func(t *testing.T) {
			min, max, ok := MinMax(tt.in)
			if min != tt.min || max != tt.max || ok != tt.ok {
				t.Fatalf("MinMax(%v) = %d, %d, %v; want %d, %d, %v", tt.in, min, max, ok, tt.min, tt.max, tt.ok)
			}
		})
	}
}

func TestWeekday(t *testing.T) {
	names := map[Weekday]string{
		Monday: "Mon", Tuesday: "Tue", Wednesday: "Wed", Thursday: "Thu",
		Friday: "Fri", Saturday: "Sat", Sunday: "Sun", 9: "Weekday(9)", -1: "Weekday(-1)",
	}
	for d, want := range names {
		if got := d.String(); got != want {
			t.Errorf("Weekday(%d).String() = %q, want %q", int(d), got, want)
		}
	}
	for d, want := range map[Weekday]bool{Monday: false, Friday: false, Saturday: true, Sunday: true} {
		if got := d.IsWeekend(); got != want {
			t.Errorf("%v.IsWeekend() = %v, want %v", d, got, want)
		}
	}
}

func TestFizzBuzz(t *testing.T) {
	want := []string{"1", "2", "Fizz", "4", "Buzz", "Fizz", "7", "8", "Fizz", "Buzz", "11", "Fizz", "13", "14", "FizzBuzz"}
	if got := FizzBuzz(15); !reflect.DeepEqual(got, want) {
		t.Fatalf("FizzBuzz(15) = %v", got)
	}
	for _, n := range []int{0, -3} {
		if got := FizzBuzz(n); len(got) != 0 {
			t.Fatalf("FizzBuzz(%d) = %v, want empty", n, got)
		}
	}
}

func TestClassify(t *testing.T) {
	for n, want := range map[int]string{-5: "negative", 0: "zero", 1: "small", 9: "small", 10: "large", 1000: "large"} {
		if got := Classify(n); got != want {
			t.Errorf("Classify(%d) = %q, want %q", n, got, want)
		}
	}
}

func TestDivMod(t *testing.T) {
	tests := []struct{ a, b, q, r int }{
		{7, 2, 3, 1},
		{-7, 2, -3, -1}, // усечение к нулю, как в C#
		{7, -2, -3, 1},
		{0, 5, 0, 0},
	}
	for _, tt := range tests {
		q, r, err := DivMod(tt.a, tt.b)
		if err != nil || q != tt.q || r != tt.r {
			t.Errorf("DivMod(%d, %d) = %d, %d, %v; want %d, %d, nil", tt.a, tt.b, q, r, err, tt.q, tt.r)
		}
	}
	if _, _, err := DivMod(1, 0); !errors.Is(err, ErrDivideByZero) {
		t.Fatalf("err = %v, want ErrDivideByZero", err)
	}
}
