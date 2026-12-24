package structs

import (
	"errors"
	"testing"
)

func TestStack(t *testing.T) {
	var s Stack // нулевое значение должно быть пригодным
	if s.Len() != 0 {
		t.Fatalf("Len = %d", s.Len())
	}
	if v, ok := s.Pop(); ok || v != 0 {
		t.Fatalf("Pop on empty = %d, %v", v, ok)
	}
	s.Push(1)
	s.Push(2)
	s.Push(3)
	if s.Len() != 3 {
		t.Fatalf("Len = %d", s.Len())
	}
	for _, want := range []int{3, 2, 1} {
		if v, ok := s.Pop(); !ok || v != want {
			t.Fatalf("Pop = %d, %v; want %d, true", v, ok, want)
		}
	}
	if _, ok := s.Pop(); ok {
		t.Fatal("stack should be empty")
	}
}

func TestGreet(t *testing.T) {
	p := Person{Name: "Ann"}
	if got := p.Greet(); got != "Hi, I'm Ann" {
		t.Fatalf("Person.Greet = %q", got)
	}
	e := Employee{Person: Person{Name: "Bob"}, Salary: 100}
	if got, want := e.Greet(), "Hi, I'm Bob, salary 100"; got != want {
		t.Fatalf("Employee.Greet = %q, want %q", got, want)
	}
	if e.Name != "Bob" { // поле встроенной структуры продвинуто
		t.Fatalf("e.Name = %q", e.Name)
	}
}

func TestAccount(t *testing.T) {
	a := NewAccount("ann")
	if a.Owner() != "ann" || a.Balance() != 0 {
		t.Fatalf("new account: %q %d", a.Owner(), a.Balance())
	}
	if err := a.Deposit(100); err != nil || a.Balance() != 100 {
		t.Fatalf("Deposit: %v, balance %d", err, a.Balance())
	}
	if err := a.Withdraw(30); err != nil || a.Balance() != 70 {
		t.Fatalf("Withdraw: %v, balance %d", err, a.Balance())
	}
	if err := a.Withdraw(71); !errors.Is(err, ErrInsufficientFunds) || a.Balance() != 70 {
		t.Fatalf("overdraw: %v, balance %d", err, a.Balance())
	}
	for _, n := range []int{0, -5} {
		if err := a.Deposit(n); !errors.Is(err, ErrInvalidAmount) {
			t.Fatalf("Deposit(%d) = %v", n, err)
		}
		if err := a.Withdraw(n); !errors.Is(err, ErrInvalidAmount) {
			t.Fatalf("Withdraw(%d) = %v", n, err)
		}
	}
	if a.Balance() != 70 {
		t.Fatalf("balance changed by failed operations: %d", a.Balance())
	}
}

func TestRect(t *testing.T) {
	r := Rect{W: 2, H: 3}
	if r.Area() != 6 {
		t.Fatalf("Area = %v", r.Area())
	}

	big := r.Scaled(2)
	if big != (Rect{W: 4, H: 6}) || r != (Rect{W: 2, H: 3}) {
		t.Fatalf("Scaled changed the receiver or returned wrong value: r=%v big=%v", r, big)
	}

	r.Scale(3)
	if r != (Rect{W: 6, H: 9}) {
		t.Fatalf("Scale in place: r=%v", r)
	}
}
