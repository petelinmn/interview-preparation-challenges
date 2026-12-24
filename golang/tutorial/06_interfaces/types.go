package interfaces

import "errors"

// Shape — фигура с площадью и периметром.
type Shape interface {
	Area() float64
	Perimeter() float64
}

// Circle — круг радиуса R.
type Circle struct{ R float64 }

// Rect — прямоугольник.
type Rect struct{ W, H float64 }

// Temperature — температура в градусах Цельсия.
type Temperature float64

var (
	// ErrUnknownShape — NewShape не знает такой тип фигуры.
	ErrUnknownShape = errors.New("unknown shape")
	// ErrBadDimensions — неверное число размеров или размер не положителен.
	ErrBadDimensions = errors.New("bad dimensions")
)
