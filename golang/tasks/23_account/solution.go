//go:build solution

package account

import (
	"fmt"
)

// ============================================================================
// РЕШЕНИЕ задачи 23. Не подглядывай, пока не попробуешь сам :)
// ============================================================================
//
// Вопросы интервьюеру: идемпотентность (ключ операции), история, лимиты,
// распределённые переводы (saga, а не мьютексы).
//
// Разбор.
//   - Деньги — целые минимальные единицы: float64 не может точно хранить 0.1.
//   - Deadlock при Transfer(A,B) и Transfer(B,A): первый держит A и ждёт B,
//     второй держит B и ждёт A. Решение — единый порядок захвата (по ID):
//     цикл ожидания невозможен.
//   - Атомарность: после захвата обоих мьютексов проверяем баланс и меняем оба
//     поля; ни одна другая горутина не увидит промежуточного состояния.
//   - Типизированная ошибка (*InsufficientFundsError) несёт данные; метод Is
//     связывает её с sentinel-ошибкой, поэтому работают оба способа проверки:
//     errors.Is(err, ErrInsufficientFunds) и errors.As(err, &target).
//   - fmt.Errorf("...: %w", err) оборачивает ошибку и сохраняет цепочку.
//   - Bank.Total берёт блокировку реестра, затем блокирует счета по одному: сумма
//     корректна только когда переводы не идут; для моментального снимка нужна
//     глобальная блокировка. В тестах Total вызывается после остановки переводов.
//
// Что обычно спрашивают дальше:
//   - Блокировка в БД (SELECT ... FOR UPDATE), оптимистичные версии.
//   - Идемпотентные ключи и outbox-паттерн.
// ============================================================================

func NewAccount(id string, balance int64) *Account {
	return &Account{id: id, balance: balance}
}

func (a *Account) ID() string { return a.id }

func (a *Account) Balance() int64 {
	a.mu.Lock()
	defer a.mu.Unlock()
	return a.balance
}

func (a *Account) Deposit(amount int64) error {
	if amount <= 0 {
		return ErrInvalidAmount
	}
	a.mu.Lock()
	defer a.mu.Unlock()
	a.balance += amount
	return nil
}

func (a *Account) withdrawLocked(amount int64) error {
	if amount <= 0 {
		return ErrInvalidAmount
	}
	if a.balance < amount {
		return &InsufficientFundsError{ID: a.id, Balance: a.balance, Needed: amount}
	}
	a.balance -= amount
	return nil
}

func (a *Account) Withdraw(amount int64) error {
	a.mu.Lock()
	defer a.mu.Unlock()
	return a.withdrawLocked(amount)
}

func Transfer(from, to *Account, amount int64) error {
	if from == to {
		return ErrSameAccount
	}
	first, second := from, to
	if second.id < first.id {
		first, second = second, first
	}
	first.mu.Lock()
	defer first.mu.Unlock()
	second.mu.Lock()
	defer second.mu.Unlock()

	if err := from.withdrawLocked(amount); err != nil {
		return fmt.Errorf("transfer %s->%s: %w", from.id, to.id, err)
	}
	to.balance += amount
	return nil
}

func NewBank() *Bank {
	return &Bank{accounts: make(map[string]*Account)}
}

func (b *Bank) Open(id string, initial int64) (*Account, error) {
	if initial < 0 {
		return nil, ErrInvalidAmount
	}
	b.mu.Lock()
	defer b.mu.Unlock()
	if _, exists := b.accounts[id]; exists {
		return nil, ErrDuplicateID
	}
	account := NewAccount(id, initial)
	b.accounts[id] = account
	return account, nil
}

func (b *Bank) Get(id string) (*Account, bool) {
	b.mu.Lock()
	defer b.mu.Unlock()
	account, ok := b.accounts[id]
	return account, ok
}

func (b *Bank) Total() int64 {
	b.mu.Lock()
	defer b.mu.Unlock()
	var total int64
	for _, account := range b.accounts {
		total += account.Balance()
	}
	return total
}
