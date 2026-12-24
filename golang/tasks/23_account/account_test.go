package account

import (
	"errors"
	"fmt"
	"sync"
	"testing"
)

func TestDepositWithdraw(t *testing.T) {
	a := NewAccount("a", 100)
	if err := a.Deposit(50); err != nil || a.Balance() != 150 {
		t.Fatalf("deposit: %v, balance %d", err, a.Balance())
	}
	if err := a.Withdraw(30); err != nil || a.Balance() != 120 {
		t.Fatalf("withdraw: %v, balance %d", err, a.Balance())
	}
	for _, amount := range []int64{0, -5} {
		if !errors.Is(a.Deposit(amount), ErrInvalidAmount) || !errors.Is(a.Withdraw(amount), ErrInvalidAmount) {
			t.Fatalf("amount %d must be invalid", amount)
		}
	}
	if a.ID() != "a" {
		t.Fatalf("id = %q", a.ID())
	}
}

func TestInsufficientFunds_IsAndAs(t *testing.T) {
	a := NewAccount("a", 10)
	err := a.Withdraw(25)
	if !errors.Is(err, ErrInsufficientFunds) {
		t.Fatalf("errors.Is failed: %v", err)
	}
	var detail *InsufficientFundsError
	if !errors.As(err, &detail) {
		t.Fatalf("errors.As failed: %v", err)
	}
	if detail.ID != "a" || detail.Balance != 10 || detail.Needed != 25 {
		t.Fatalf("detail = %+v", detail)
	}
	if a.Balance() != 10 {
		t.Fatalf("balance changed to %d", a.Balance())
	}
}

func TestTransfer(t *testing.T) {
	a, b := NewAccount("a", 100), NewAccount("b", 0)
	if err := Transfer(a, b, 40); err != nil {
		t.Fatal(err)
	}
	if a.Balance() != 60 || b.Balance() != 40 {
		t.Fatalf("a=%d b=%d", a.Balance(), b.Balance())
	}
}

func TestTransfer_ErrorsAreWrappedAndAtomic(t *testing.T) {
	a, b := NewAccount("a", 10), NewAccount("b", 0)
	err := Transfer(a, b, 50)
	if !errors.Is(err, ErrInsufficientFunds) {
		t.Fatalf("err = %v", err)
	}
	if err.Error() == "" || err == ErrInsufficientFunds {
		t.Fatalf("error must be wrapped with context: %v", err)
	}
	if a.Balance() != 10 || b.Balance() != 0 {
		t.Fatalf("balances changed: a=%d b=%d", a.Balance(), b.Balance())
	}
	if err := Transfer(a, b, 0); !errors.Is(err, ErrInvalidAmount) {
		t.Fatalf("zero amount err = %v", err)
	}
}

func TestTransfer_SameAccount(t *testing.T) {
	a := NewAccount("a", 10)
	if err := Transfer(a, a, 5); !errors.Is(err, ErrSameAccount) {
		t.Fatalf("err = %v", err)
	}
	if a.Balance() != 10 {
		t.Fatalf("balance = %d", a.Balance())
	}
}

func TestTransfer_OppositeDirectionsDoNotDeadlockAndKeepTotal(t *testing.T) {
	a, b := NewAccount("a", 1_000_000), NewAccount("b", 1_000_000)
	var wg sync.WaitGroup
	for i := 0; i < 8; i++ {
		wg.Add(2)
		go func() {
			defer wg.Done()
			for j := 0; j < 2000; j++ {
				_ = Transfer(a, b, 3)
			}
		}()
		go func() {
			defer wg.Done()
			for j := 0; j < 2000; j++ {
				_ = Transfer(b, a, 2)
			}
		}()
	}
	wg.Wait()
	if total := a.Balance() + b.Balance(); total != 2_000_000 {
		t.Fatalf("money is not conserved: %d", total)
	}
}

func TestBank(t *testing.T) {
	bank := NewBank()
	a, err := bank.Open("a", 100)
	if err != nil || a == nil {
		t.Fatalf("open: %v", err)
	}
	if _, err := bank.Open("a", 5); !errors.Is(err, ErrDuplicateID) {
		t.Fatalf("duplicate err = %v", err)
	}
	if _, err := bank.Open("neg", -1); !errors.Is(err, ErrInvalidAmount) {
		t.Fatalf("negative err = %v", err)
	}
	if _, err := bank.Open("b", 0); err != nil {
		t.Fatal(err)
	}
	got, ok := bank.Get("a")
	if !ok || got != a {
		t.Fatal("Get must return the same account")
	}
	if _, ok := bank.Get("zzz"); ok {
		t.Fatal("unknown id must not be found")
	}
	if bank.Total() != 100 {
		t.Fatalf("total = %d", bank.Total())
	}
}

func TestBank_ConcurrentOpen(t *testing.T) {
	bank := NewBank()
	var wg sync.WaitGroup
	for i := 0; i < 50; i++ {
		wg.Add(1)
		go func() {
			defer wg.Done()
			_, _ = bank.Open(fmt.Sprintf("acc-%d", i%10), 10)
		}()
	}
	wg.Wait()
	if bank.Total() != 100 {
		t.Fatalf("total = %d, want 100 (10 unique accounts)", bank.Total())
	}
}
