//go:build !solution

package account

// ============================================================================
// Задача 23: банковский счёт — ошибки, errors.Is/As и конкурентность
// ============================================================================
//
// Контекст. Сервис переводит деньги между счетами. Нужны типизированные
// ошибки и защита от гонок и взаимных блокировок (deadlock).
//
// Требования:
//  1. NewAccount(id string, balance int64) *Account. Деньги — целые копейки
//     (int64). Balance() int64 — потокобезопасно.
//  2. Deposit(amount) error: amount <= 0 -> ErrInvalidAmount. Withdraw(amount)
//     error: amount <= 0 -> ErrInvalidAmount; не хватает денег ->
//     *InsufficientFundsError{ID, Balance, Needed} (реализует error;
//     errors.As должен находить его; errors.Is(err, ErrInsufficientFunds)
//     тоже должно быть истинным — реализуй метод Is).
//  3. Transfer(from, to *Account, amount int64) error — атомарный перевод:
//     либо оба изменения, либо ни одного. from == to -> ErrSameAccount.
//     Ошибки Withdraw возвращаются обёрнутыми: fmt.Errorf("transfer %s->%s:
//     %w", ...). Параллельные переводы A->B и B->A НЕ должны вызывать
//     deadlock: блокируй счета в порядке возрастания ID. Сумма денег в системе
//     сохраняется при любом числе параллельных переводов.
//  4. Bank — реестр: NewBank(), Open(id string, initial int64) (*Account, error)
//     (повтор id -> ErrDuplicateID; initial < 0 -> ErrInvalidAmount),
//     Get(id) (*Account, bool), Total() int64 — сумма по всем счетам.
//
// Подумай, прежде чем писать:
//   - Какие вопросы задать интервьюеру? (Идемпотентность перевода? История
//      операций? Блокировка на уровне БД вместо mutex?)
//   - Как возникает deadlock при двух мьютексах и как его избежать порядком?
//   - Чем errors.Is отличается от errors.As? Когда нужен метод Is/Unwrap?
//   - Почему float64 для денег — ошибка?
//
// Проверка:  go test -race ./tasks/23_account
//            go test -race -tags solution ./tasks/23_account   (против решения)
//
// Подсказки, если застрянешь (читай по одной):
//  1. first, second := from, to; if second.id < first.id { first, second = second, first }.
//  2. Внутренние методы без блокировки (withdrawLocked) удобны для Transfer.
// ============================================================================

func NewAccount(id string, balance int64) *Account {
	panic("not implemented")
}

func (a *Account) ID() string {
	panic("not implemented")
}

func (a *Account) Balance() int64 {
	panic("not implemented")
}

func (a *Account) Deposit(amount int64) error {
	panic("not implemented")
}

func (a *Account) Withdraw(amount int64) error {
	panic("not implemented")
}

func Transfer(from, to *Account, amount int64) error {
	panic("not implemented")
}

func NewBank() *Bank {
	panic("not implemented")
}

func (b *Bank) Open(id string, initial int64) (*Account, error) {
	panic("not implemented")
}

func (b *Bank) Get(id string) (*Account, bool) {
	panic("not implemented")
}

func (b *Bank) Total() int64 {
	panic("not implemented")
}
