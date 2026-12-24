//go:build solution

package structs

import "fmt"

// Разбор. Нулевое значение Stack (nil-срез внутри) уже рабочее:
// append к nil-срезу создаёт массив, конструктор не нужен.
func (s *Stack) Push(v int) {
	s.items = append(s.items, v)
}

func (s *Stack) Pop() (int, bool) {
	if len(s.items) == 0 {
		return 0, false
	}
	last := len(s.items) - 1
	v := s.items[last]
	s.items = s.items[:last]
	return v, true
}

func (s *Stack) Len() int {
	return len(s.items)
}

func (p Person) Greet() string {
	return "Hi, I'm " + p.Name
}

// Разбор. Employee.Greet затеняет Person.Greet. Вызвать версию встроенного
// типа можно только явно, через имя поля e.Person.
func (e Employee) Greet() string {
	return fmt.Sprintf("%s, salary %d", e.Person.Greet(), e.Salary)
}

func NewAccount(owner string) *Account {
	return &Account{owner: owner}
}

func (a *Account) Owner() string { return a.owner }

func (a *Account) Balance() int { return a.balance }

func (a *Account) Deposit(n int) error {
	if n <= 0 {
		return ErrInvalidAmount
	}
	a.balance += n
	return nil
}

func (a *Account) Withdraw(n int) error {
	if n <= 0 {
		return ErrInvalidAmount
	}
	if n > a.balance {
		return ErrInsufficientFunds
	}
	a.balance -= n
	return nil
}

func (r Rect) Area() float64 {
	return r.W * r.H
}

func (r Rect) Scaled(k float64) Rect {
	return Rect{W: r.W * k, H: r.H * k}
}

func (r *Rect) Scale(k float64) {
	r.W *= k
	r.H *= k
}
