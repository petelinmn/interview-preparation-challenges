//go:build !solution

package generics

// ============================================================================
// Задача 7: дженерики — множество и функции над срезами
// ============================================================================
//
// Контекст. В проекте не хватает маленьких обобщённых утилит. Нужно множество
// и три «функциональных» помощника. Это проверка, понимаешь ли ты ограничения
// типов (constraints), а не только синтаксис.
//
// Требования (Set[T comparable]):
//  1. NewSet(items ...T) создаёт множество из элементов (повторы схлопываются).
//     Нулевое значение Set тоже можно читать (Has, Len), а Add работает и на
//     нём: карта создаётся лениво.
//  2. Add(v) добавляет, Remove(v) убирает (неизвестный — без ошибки),
//     Has(v) — есть ли, Len() — размер.
//  3. Union(other), Intersect(other), Difference(other) возвращают НОВОЕ
//     множество, ни одно из исходных не меняется. Difference — элементы
//     получателя, которых нет в other.
//  4. Sorted(less) возвращает элементы срезом в порядке less(a, b) — карта
//     порядка не хранит, поэтому порядок задаёт вызывающий.
//
// Требования (функции):
//  5. Map(s, f) — срез результатов f для каждого элемента, того же порядка.
//     Пустой/nil вход -> пустой (не nil) результат.
//  6. Filter(s, keep) — новый срез элементов, прошедших проверку, порядок
//     сохраняется. Исходный срез не меняется.
//  7. GroupBy(s, key) — карта «ключ -> элементы с этим ключом» в порядке
//     появления.
//
// Подумай, прежде чем писать:
//   - Какие вопросы задать интервьюеру? (Нужна ли потокобезопасность? Какие
//     типы будут ключами? Зачем вообще дженерики, если есть interface{}?)
//   - Чем comparable отличается от any? Почему для ключа карты нужен comparable?
//   - Почему Map нельзя сделать методом у Set[T], если результат — другой тип?
//   - Что такое «нулевое значение полезно» применительно к Set?
//
// Проверка:  go test ./tasks/07_generics
//            go test -tags solution ./tasks/07_generics   (против решения)
//
// Подсказки, если застрянешь (читай по одной):
//  1. struct{} занимает 0 байт: удобно как значение карты-множества.
//  2. Методы не могут вводить новые параметры типа; такие операции — функции.
//  3. slices.SortFunc(out, func(a, b T) int { ... }) — но less возвращает bool.
// ============================================================================

func NewSet[T comparable](items ...T) *Set[T] {
	panic("not implemented")
}

func (s *Set[T]) Add(v T) {
	panic("not implemented")
}

func (s *Set[T]) Remove(v T) {
	panic("not implemented")
}

func (s *Set[T]) Has(v T) bool {
	panic("not implemented")
}

func (s *Set[T]) Len() int {
	panic("not implemented")
}

func (s *Set[T]) Union(other *Set[T]) *Set[T] {
	panic("not implemented")
}

func (s *Set[T]) Intersect(other *Set[T]) *Set[T] {
	panic("not implemented")
}

func (s *Set[T]) Difference(other *Set[T]) *Set[T] {
	panic("not implemented")
}

func (s *Set[T]) Sorted(less func(a, b T) bool) []T {
	panic("not implemented")
}

func Map[T, R any](s []T, f func(T) R) []R {
	panic("not implemented")
}

func Filter[T any](s []T, keep func(T) bool) []T {
	panic("not implemented")
}

func GroupBy[T any, K comparable](s []T, key func(T) K) map[K][]T {
	panic("not implemented")
}
