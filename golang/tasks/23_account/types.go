package account

import (
	"errors"
	"fmt"
	"sync"
)

var (
	ErrInvalidAmount     = errors.New("invalid amount")
	ErrInsufficientFunds = errors.New("insufficient funds")
	ErrSameAccount       = errors.New("same account")
	ErrDuplicateID       = errors.New("duplicate account id")
)

// InsufficientFundsError — недостаточно средств; содержит детали.
type InsufficientFundsError struct {
	ID      string
	Balance int64
	Needed  int64
}

func (e *InsufficientFundsError) Error() string {
	return fmt.Sprintf("account %s: balance %d, needed %d", e.ID, e.Balance, e.Needed)
}

// Is позволяет errors.Is(err, ErrInsufficientFunds).
func (e *InsufficientFundsError) Is(target error) bool {
	return target == ErrInsufficientFunds
}

// Account — счёт с потокобезопасным балансом.
type Account struct {
	mu      sync.Mutex
	id      string
	balance int64
}

// Bank — реестр счетов.
type Bank struct {
	mu       sync.Mutex
	accounts map[string]*Account
}
