//go:build !solution

package structs

// ============================================================================
// Урок 5: структуры и методы. Упражнения
// ============================================================================
//
// Проверка: go test ./tutorial/05_structs
//           go test -tags solution ./tutorial/05_structs   (против решения)
//
// ============================================================================

// Push кладёт значение на вершину стека.
// Получатель — указатель, потому что метод меняет стек.
func (s *Stack) Push(v int) {
	panic("not implemented")
}

// Pop снимает значение с вершины. Для пустого стека возвращает 0, false.
func (s *Stack) Pop() (int, bool) {
	panic("not implemented")
}

// Len возвращает число элементов в стеке.
func (s *Stack) Len() int {
	panic("not implemented")
}

// Greet возвращает приветствие "Hi, I'm Ann".
func (p Person) Greet() string {
	panic("not implemented")
}

// Greet у Employee затеняет Greet встроенного Person и возвращает
// "Hi, I'm Ann, salary 100": имя берётся из встроенной структуры, а начало
// фразы — вызовом e.Person.Greet().
func (e Employee) Greet() string {
	panic("not implemented")
}

// NewAccount создаёт счёт с нулевым балансом.
func NewAccount(owner string) *Account {
	panic("not implemented")
}

// Owner возвращает владельца счёта.
func (a *Account) Owner() string {
	panic("not implemented")
}

// Balance возвращает баланс.
func (a *Account) Balance() int {
	panic("not implemented")
}

// Deposit добавляет n к балансу. При n <= 0 возвращает ErrInvalidAmount,
// баланс не меняется.
func (a *Account) Deposit(n int) error {
	panic("not implemented")
}

// Withdraw снимает n со счёта. При n <= 0 — ErrInvalidAmount,
// при нехватке денег — ErrInsufficientFunds; баланс в обоих случаях не меняется.
func (a *Account) Withdraw(n int) error {
	panic("not implemented")
}

// Area возвращает площадь. Получатель — значение: метод ничего не меняет.
func (r Rect) Area() float64 {
	panic("not implemented")
}

// Scaled возвращает НОВЫЙ прямоугольник, увеличенный в k раз; исходный не меняется.
func (r Rect) Scaled(k float64) Rect {
	panic("not implemented")
}

// Scale увеличивает прямоугольник в k раз НА МЕСТЕ (получатель — указатель).
func (r *Rect) Scale(k float64) {
	panic("not implemented")
}
