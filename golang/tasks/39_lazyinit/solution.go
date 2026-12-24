//go:build solution

package lazyinit

import (
	"context"
	"time"
)

// ============================================================================
// РЕШЕНИЕ задачи 39. Не подглядывай, пока не попробуешь сам :)
// ============================================================================
//
// Вопросы интервьюеру: повторять ли после ошибки и с каким backoff, можно ли
// отдавать устаревшее, нужен ли Reset, как отменять долгий init.
//
// Разбор.
//   - sync.Once вызывает функцию ровно один раз НАВСЕГДА: после ошибки
//     повтор невозможен, а паника «потребляет» Once (повторный Do — no-op, и
//     значение останется нулевым без признака ошибки). sync.OnceValues так же.
//   - Здесь используем схему «полёт» (flight): первый Get регистрирует
//     flight и выполняет init без мьютекса; остальные ждут канал done. По
//     окончании: успех -> done=true; ошибка -> flight сбрасывается, и
//     следующий Get попробует снова.
//   - Паника: defer закрывает flight с ErrInitPanicked (ждущие не повисают),
//     снимает регистрацию и пробрасывает панику дальше (recover + panic).
//   - GetCtx: ждёт либо flight.done, либо ctx.Done(). Инициатор выполняет init
//     в отдельной горутине именно ради этого: уход по ctx не должен отменять
//     init и не должен оставлять flight без исполнителя.
//   - TTLValue: поверх Lazy; по истечении срока значение обновляется. При
//     ошибке обновления отдаём старое значение (stale-while-error), а ошибку
//     сохраняем в lastErr — иначе проблема остаётся незамеченной.
//
// Что обычно спрашивают дальше:
//   - singleflight, sync.OnceFunc, double-checked locking и модель памяти Go.
// ============================================================================

func NewLazy[T any](init func() (T, error)) *Lazy[T] { return &Lazy[T]{init: init} }

func (l *Lazy[T]) start() (*flight[T], bool, T) {
	l.mu.Lock()
	defer l.mu.Unlock()
	if l.done {
		return nil, false, l.val
	}
	if l.flight != nil {
		return l.flight, false, l.val
	}
	f := &flight[T]{done: make(chan struct{})}
	l.flight = f
	return f, true, l.val
}

func (l *Lazy[T]) run(f *flight[T]) (panicked any) {
	finished := false
	defer func() {
		if !finished {
			panicked = recover()
			f.err = ErrInitPanicked
		}
		l.mu.Lock()
		if f.err == nil {
			l.done, l.val = true, f.val
		}
		l.flight = nil
		l.mu.Unlock()
		close(f.done)
	}()
	f.val, f.err = l.init()
	finished = true
	return nil
}

func (l *Lazy[T]) Get() (T, error) {
	f, leader, val := l.start()
	if f == nil {
		return val, nil
	}
	if leader {
		if p := l.run(f); p != nil {
			panic(p)
		}
		return f.val, f.err
	}
	<-f.done
	return f.val, f.err
}

func (l *Lazy[T]) GetCtx(ctx context.Context) (T, error) {
	f, leader, val := l.start()
	if f == nil {
		return val, nil
	}
	if leader {
		go func() {
			defer func() { _ = recover() }()
			l.run(f)
		}()
	}
	select {
	case <-f.done:
		return f.val, f.err
	case <-ctx.Done():
		var zero T
		return zero, ctx.Err()
	}
}

func (l *Lazy[T]) Reset() {
	l.mu.Lock()
	defer l.mu.Unlock()
	var zero T
	l.done, l.val = false, zero
}

func NewTTLValue[T any](ttl time.Duration, init func() (T, error)) *TTLValue[T] {
	return &TTLValue[T]{ttl: ttl, l: NewLazy(init)}
}

func (v *TTLValue[T]) Get() (T, error) {
	v.mu.Lock()
	if v.has && time.Now().Before(v.expires) {
		cur := v.cur
		v.mu.Unlock()
		return cur, nil
	}
	v.mu.Unlock()

	v.l.Reset()
	val, err := v.l.Get()

	v.mu.Lock()
	defer v.mu.Unlock()
	if err != nil {
		v.lastErr = err
		if v.has {
			return v.cur, nil
		}
		var zero T
		return zero, err
	}
	v.lastErr = nil
	v.has, v.cur = true, val
	v.expires = time.Now().Add(v.ttl)
	return val, nil
}

func (v *TTLValue[T]) LastErr() error {
	v.mu.Lock()
	defer v.mu.Unlock()
	return v.lastErr
}
