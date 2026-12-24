//go:build solution

package circuitbreaker

import "time"

// ============================================================================
// РЕШЕНИЕ задачи 25. Не подглядывай, пока не попробуешь сам :)
// ============================================================================
//
// Вопросы интервьюеру: окно по доле ошибок, метрики и алерты, гранулярность
// (на сервис/эндпоинт), поведение при таймаутах.
//
// Разбор.
//   - Три состояния: Closed (нормально), Open (быстрый отказ без вызова —
//     даём сервису «отдохнуть»), HalfOpen (осторожная проверка). Без HalfOpen
//     после таймера сразу хлынул бы весь трафик и снова уронил сервис.
//   - Состояние Open → HalfOpen определяется ВРЕМЕНЕМ, поэтому State() сам
//     вычисляет текущее состояние при чтении, не требуя вызовов.
//   - Схема «before/after»: before() под мьютексом решает, пускать ли вызов
//     (и считает пробные), затем fn вызывается БЕЗ мьютекса (иначе медленный
//     вызов блокирует все остальные), after() под мьютексом фиксирует итог.
//   - Паника: defer вызывает after как неудачу и пробрасывает панику; без
//     этого счётчик пробных вызовов «утёк» бы и предохранитель навсегда
//     остался бы в HalfOpen.
//   - IsFailure отделяет «сервис болен» от «клиент ошибся» (404, 400).
//   - Счётчик «подряд идущих» — самый простой критерий; на практике чаще
//     скользящее окно и доля ошибок.
//
// Что обычно спрашивают дальше:
//   - sony/gobreaker, bulkhead, retry с backoff вместе с предохранителем.
// ============================================================================

func New(cfg Config) *Breaker {
	if cfg.Threshold <= 0 {
		cfg.Threshold = 5
	}
	if cfg.HalfOpenMax <= 0 {
		cfg.HalfOpenMax = 1
	}
	if cfg.Cooldown <= 0 {
		cfg.Cooldown = 30 * time.Second
	}
	return &Breaker{cfg: cfg}
}

func (b *Breaker) currentLocked() State {
	if b.state == Open && time.Since(b.openedAt) >= b.cfg.Cooldown {
		b.state = HalfOpen
		b.probes = 0
	}
	return b.state
}

func (b *Breaker) State() State {
	b.mu.Lock()
	defer b.mu.Unlock()
	return b.currentLocked()
}

func (b *Breaker) before() (probe bool, err error) {
	b.mu.Lock()
	defer b.mu.Unlock()
	switch b.currentLocked() {
	case Open:
		return false, ErrOpen
	case HalfOpen:
		if b.probes >= b.cfg.HalfOpenMax {
			return false, ErrTooManyProbes
		}
		b.probes++
		return true, nil
	}
	return false, nil
}

func (b *Breaker) after(probe bool, failed bool) {
	b.mu.Lock()
	defer b.mu.Unlock()
	if probe {
		if b.state != HalfOpen {
			return
		}
		b.probes--
		if failed {
			b.state = Open
			b.openedAt = time.Now()
			return
		}
		b.state = Closed
		b.failures = 0
		b.probes = 0
		return
	}
	if b.state != Closed {
		return
	}
	if !failed {
		b.failures = 0
		return
	}
	b.failures++
	if b.failures >= b.cfg.Threshold {
		b.state = Open
		b.openedAt = time.Now()
	}
}

func (b *Breaker) Do(fn func() error) (err error) {
	probe, err := b.before()
	if err != nil {
		return err
	}
	finished := false
	defer func() {
		if !finished {
			b.after(probe, true)
		}
	}()
	err = fn()
	finished = true
	failed := err != nil && (b.cfg.IsFailure == nil || b.cfg.IsFailure(err))
	b.after(probe, failed)
	return err
}
