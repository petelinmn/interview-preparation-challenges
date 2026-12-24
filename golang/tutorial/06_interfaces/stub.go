//go:build !solution

package interfaces

// ============================================================================
// Урок 6: интерфейсы. Упражнения
// ============================================================================
//
// Проверка: go test ./tutorial/06_interfaces
//           go test -tags solution ./tutorial/06_interfaces   (против решения)
//
// ============================================================================

// Area — площадь круга (math.Pi * R * R).
func (c Circle) Area() float64 {
	panic("not implemented")
}

// Perimeter — длина окружности (2 * math.Pi * R).
func (c Circle) Perimeter() float64 {
	panic("not implemented")
}

// Area — площадь прямоугольника.
func (r Rect) Area() float64 {
	panic("not implemented")
}

// Perimeter — периметр прямоугольника.
func (r Rect) Perimeter() float64 {
	panic("not implemented")
}

// TotalArea суммирует площади всех фигур. Для пустого среза — 0.
func TotalArea(shapes []Shape) float64 {
	panic("not implemented")
}

// Largest возвращает фигуру с наибольшей площадью. Для пустого среза — nil.
// При равных площадях возвращает первую из них.
func Largest(shapes []Shape) Shape {
	panic("not implemented")
}

// Describe описывает значение произвольного типа через type switch:
//
//	nil               -> "nil"
//	int               -> "int:5"
//	string            -> `string:"hi"` (строка в кавычках, %q)
//	[]int             -> "slice of 3"
//	Shape             -> "shape with area 12.00" (площадь с двумя знаками)
//	error             -> "error: <текст ошибки>"
//	любой другой тип  -> "unknown <тип>", например "unknown float64"
//
// Подсказка: switch v := x.(type); ветка nil тоже допустима; для типа
// интерфейса пишут case Shape.
func Describe(x any) string {
	panic("not implemented")
}

// String форматирует температуру с одним знаком после запятой и суффиксом:
// Temperature(21.5).String() == "21.5°C". Благодаря этому методу fmt.Println
// и %v печатают значение красиво (Temperature реализует fmt.Stringer).
func (t Temperature) String() string {
	panic("not implemented")
}

// NewShape создаёт фигуру по названию:
//
//	"circle" с одним размером (радиус) -> Circle
//	"rect" с двумя размерами (ширина, высота) -> Rect
//
// Неизвестное название — ErrUnknownShape; неверное число размеров или
// размер <= 0 — ErrBadDimensions. Вызывающий проверяет errors.Is.
func NewShape(kind string, dims ...float64) (Shape, error) {
	panic("not implemented")
}
