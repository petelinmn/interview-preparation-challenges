package interfaces

import (
	"errors"
	"fmt"
	"math"
	"testing"
)

func near(a, b float64) bool { return math.Abs(a-b) < 1e-9 }

func TestShapes(t *testing.T) {
	c := Circle{R: 2}
	if !near(c.Area(), 4*math.Pi) || !near(c.Perimeter(), 4*math.Pi) {
		t.Fatalf("circle: area=%v perimeter=%v", c.Area(), c.Perimeter())
	}
	r := Rect{W: 3, H: 4}
	if r.Area() != 12 || r.Perimeter() != 14 {
		t.Fatalf("rect: area=%v perimeter=%v", r.Area(), r.Perimeter())
	}
	var s Shape = r // Rect должен реализовывать Shape
	if s.Area() != 12 {
		t.Fatalf("through interface: %v", s.Area())
	}
}

func TestTotalAreaAndLargest(t *testing.T) {
	shapes := []Shape{Rect{W: 1, H: 1}, Rect{W: 2, H: 3}, Rect{W: 6, H: 1}}
	if got := TotalArea(shapes); got != 13 {
		t.Fatalf("TotalArea = %v", got)
	}
	if got := Largest(shapes); got != (Rect{W: 2, H: 3}) { // равная площадь 6: первая
		t.Fatalf("Largest = %v", got)
	}
	if TotalArea(nil) != 0 || Largest(nil) != nil {
		t.Fatal("empty input must give 0 and nil")
	}
}

type fakeShape struct{}

func (fakeShape) Area() float64      { return 12 }
func (fakeShape) Perimeter() float64 { return 0 }

func TestDescribe(t *testing.T) {
	tests := []struct {
		in   any
		want string
	}{
		{nil, "nil"},
		{5, "int:5"},
		{"hi", `string:"hi"`},
		{[]int{1, 2, 3}, "slice of 3"},
		{fakeShape{}, "shape with area 12.00"},
		{Circle{R: 1}, "shape with area 3.14"},
		{errors.New("boom"), "error: boom"},
		{3.5, "unknown float64"},
		{[]string{"a"}, "unknown []string"},
	}
	for _, tt := range tests {
		if got := Describe(tt.in); got != tt.want {
			t.Errorf("Describe(%#v) = %q, want %q", tt.in, got, tt.want)
		}
	}
}

func TestTemperatureStringer(t *testing.T) {
	if got := Temperature(21.5).String(); got != "21.5°C" {
		t.Fatalf("String = %q", got)
	}
	if got := fmt.Sprint(Temperature(-3)); got != "-3.0°C" { // fmt использует String()
		t.Fatalf("Sprint = %q", got)
	}
}

func TestNewShape(t *testing.T) {
	s, err := NewShape("circle", 2)
	if err != nil || s != (Circle{R: 2}) {
		t.Fatalf("circle: %v, %v", s, err)
	}
	s, err = NewShape("rect", 2, 3)
	if err != nil || s != (Rect{W: 2, H: 3}) {
		t.Fatalf("rect: %v, %v", s, err)
	}

	for _, tt := range []struct {
		kind string
		dims []float64
		want error
	}{
		{"hexagon", []float64{1}, ErrUnknownShape},
		{"circle", nil, ErrBadDimensions},
		{"circle", []float64{1, 2}, ErrBadDimensions},
		{"rect", []float64{1}, ErrBadDimensions},
		{"rect", []float64{1, 0}, ErrBadDimensions},
		{"circle", []float64{-1}, ErrBadDimensions},
	} {
		s, err := NewShape(tt.kind, tt.dims...)
		if !errors.Is(err, tt.want) {
			t.Errorf("NewShape(%q, %v) error = %v, want %v", tt.kind, tt.dims, err, tt.want)
		}
		if s != nil {
			t.Errorf("NewShape(%q, %v) = %v, want nil on error", tt.kind, tt.dims, s)
		}
	}
}
