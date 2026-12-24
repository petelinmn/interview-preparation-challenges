package calc

import (
	"errors"
	"math"
	"strings"
	"testing"
)

func TestEvalValid(t *testing.T) {
	vars := map[string]float64{"x": 3, "y": 4, "rate": 0.5}
	cases := []struct {
		expr string
		want float64
	}{
		{"1+2", 3},
		{" 1 +  2 * 3 ", 7},
		{"(1+2)*3", 9},
		{"10-4-3", 3},
		{"100/10/5", 2},
		{"7%4", 3},
		{"-3", -3},
		{"--3", 3},
		{"2*-3", -6},
		{"-2^2", -4},
		{"2^3^2", 512},
		{"2^-1", 0.5},
		{"(-2)^2", 4},
		{"3.5+.5", 4},
		{"x*y", 12},
		{"x^2+y^2", 25},
		{"rate*100", 50},
		{"min(3, 1, 2)", 1},
		{"max(x, y)", 4},
		{"abs(-7.5)", 7.5},
		{"sqrt(16)", 4},
		{"pow(2, 10)", 1024},
		{"max(1, min(5, 2*3)) + 1", 6},
		{"((((1))))", 1},
		{"2 * (3 + 4) - 5 / (1 + 1)", 11.5},
	}
	for _, c := range cases {
		got, err := Eval(c.expr, vars)
		if err != nil || math.Abs(got-c.want) > 1e-9 {
			t.Errorf("%q = %v, %v; want %v", c.expr, got, err, c.want)
		}
	}
}

func TestEvalErrorsHavePositions(t *testing.T) {
	cases := []struct {
		expr string
		pos  int
		msg  string
	}{
		{"", 0, "empty"},
		{"   ", 0, "empty"},
		{"1/0", 1, "division by zero"},
		{"5 % 0", 2, "division by zero"},
		{"(1+2", 4, "closing"},
		{"1+2)", 3, "unexpected"},
		{"1 2", 2, "unexpected"},
		{"1 + $", 4, "unexpected"},
		{"1 +", 3, "end"},
		{"foo + 1", 0, "unknown variable"},
		{"1 + bar", 4, "unknown variable"},
		{"sqrt(-1)", 0, "negative"},
		{"nope(1)", 0, "unknown function"},
		{"abs(1, 2)", 0, "arguments"},
		{"pow(1)", 0, "arguments"},
		{"max()", 0, "arguments"},
		{"1..2", 0, "invalid number"},
	}
	for _, c := range cases {
		_, err := Eval(c.expr, nil)
		var ee *EvalError
		if !errors.As(err, &ee) {
			t.Errorf("%q: err = %v, want *EvalError", c.expr, err)
			continue
		}
		if ee.Pos != c.pos || !strings.Contains(ee.Msg, c.msg) {
			t.Errorf("%q: got pos %d %q, want pos %d containing %q", c.expr, ee.Pos, ee.Msg, c.pos, c.msg)
		}
	}
}

func TestNoPanicsOnGarbage(t *testing.T) {
	garbage := []string{"((((", "))))", "+", "*2", "1+*2", "()", "max(,)", "1,2", "^", "2^", "-", "--", "x", "1e5", "💥", "\x00", "1 + (2 * (3 + ", "min(1,", "min(1 2)"}
	for _, g := range garbage {
		if _, err := Eval(g, nil); err == nil {
			t.Errorf("%q: expected an error", g)
		}
	}
}

func TestDeepNestingIsRejectedNotCrashed(t *testing.T) {
	deep := strings.Repeat("(", 100000) + "1" + strings.Repeat(")", 100000)
	if _, err := Eval(deep, nil); err == nil || !strings.Contains(err.Error(), "deeply") {
		t.Fatalf("err = %v", err)
	}
	if v, err := Eval(strings.Repeat("(", 150)+"1"+strings.Repeat(")", 150), nil); err != nil || v != 1 {
		t.Fatalf("150 levels must work: %v, %v", v, err)
	}
	if _, err := Eval(strings.Repeat("-", 100000)+"1", nil); err == nil {
		t.Fatal("long unary chain must be rejected")
	}
}

func TestPrecedenceMatchesGrammar(t *testing.T) {
	cases := map[string]float64{
		"2+3*4^2":     50,
		"-2*3":        -6,
		"2*3^2":       18,
		"10-2*3+4":    8,
		"2^2*3":       12,
		"-x^2+1":      -8,
		"8/2*2":       8,
		"7-3-2":       2,
		"2^3%5":       3,
		"1+2-3+4":     4,
		"10%4*2":      4,
		"abs(-2)^2":   4,
		"-abs(-2)":    -2,
		"2^(1+1)":     4,
		"max(1,2)*3":  6,
		"2*max(1, 2)": 4,
	}
	for expr, want := range cases {
		got, err := Eval(expr, map[string]float64{"x": 3})
		if err != nil || math.Abs(got-want) > 1e-9 {
			t.Errorf("%q = %v, %v; want %v", expr, got, err, want)
		}
	}
}
