//go:build solution

package interfaces

import (
	"fmt"
	"math"
)

// Проверка на этапе компиляции: Circle и Rect реализуют Shape.
var (
	_ Shape = Circle{}
	_ Shape = Rect{}
)

func (c Circle) Area() float64      { return math.Pi * c.R * c.R }
func (c Circle) Perimeter() float64 { return 2 * math.Pi * c.R }
func (r Rect) Area() float64        { return r.W * r.H }
func (r Rect) Perimeter() float64   { return 2 * (r.W + r.H) }

func TotalArea(shapes []Shape) float64 {
	var sum float64
	for _, s := range shapes {
		sum += s.Area()
	}
	return sum
}

func Largest(shapes []Shape) Shape {
	var best Shape // nil-интерфейс
	for _, s := range shapes {
		if best == nil || s.Area() > best.Area() {
			best = s
		}
	}
	return best
}

// Разбор. В type switch порядок веток важен: для значений, подходящих
// сразу под несколько ветвей (например, тип с методами Area, Perimeter и
// Error), выигрывает первая. Ветка case nil ловит именно nil-интерфейс.
func Describe(x any) string {
	switch v := x.(type) {
	case nil:
		return "nil"
	case int:
		return fmt.Sprintf("int:%d", v)
	case string:
		return fmt.Sprintf("string:%q", v)
	case []int:
		return fmt.Sprintf("slice of %d", len(v))
	case Shape:
		return fmt.Sprintf("shape with area %.2f", v.Area())
	case error:
		return "error: " + v.Error()
	default:
		return fmt.Sprintf("unknown %T", v)
	}
}

func (t Temperature) String() string {
	return fmt.Sprintf("%.1f°C", float64(t))
}

func NewShape(kind string, dims ...float64) (Shape, error) {
	for _, d := range dims {
		if d <= 0 {
			return nil, ErrBadDimensions
		}
	}
	switch kind {
	case "circle":
		if len(dims) != 1 {
			return nil, ErrBadDimensions
		}
		return Circle{R: dims[0]}, nil
	case "rect":
		if len(dims) != 2 {
			return nil, ErrBadDimensions
		}
		return Rect{W: dims[0], H: dims[1]}, nil
	default:
		return nil, ErrUnknownShape
	}
}
