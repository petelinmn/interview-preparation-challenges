//go:build solution

package debounce

import "time"

// ============================================================================
// РЕШЕНИЕ задачи 27. Не подглядывай, пока не попробуешь сам :)
// ============================================================================
//
// Вопросы интервьюеру: leading/trailing, максимальное ожидание у debounce,
// что делать с ошибкой в fn, кто владеет горутиной.
//
// Разбор.
//   - Debounce: каждый Trigger сбрасывает таймер: «вызови fn, когда
//     delay тихо». Throttle: «не чаще раза за interval, но не теряй последнее
//     событие». Первое — для поиска при вводе, второе — для прокрутки/метрик.
//   - Гонка Stop/Reset: таймер мог уже сработать, и его функция ждёт
//     мьютекс, пока мы его «отменяем». Поэтому отменённый таймер всё равно
//     может вызвать функцию. Защита — «поколение» (generation): при
//     срабатывании AfterFunc сверяет своё поколение с текущим и выходит, если
//     оно устарело.
//   - fn вызываем ВНЕ мьютекса: иначе fn, вызвавший Trigger, повис бы.
//   - Throttle: время отсчитывается от последнего фактического вызова fn;
//     отложенный (trailing) вызов один на интервал, сколько бы событий ни
//     пришло.
//   - Batcher сбрасывает по размеру ИЛИ по таймеру от первого элемента — так
//     задержка любого элемента ограничена delay.
//   - Close у Batcher отправляет остаток синхронно и отменяет таймер.
//
// Что обычно спрашивают дальше:
//   - golang.org/x/time/rate, ticker против timer, контекст для остановки.
// ============================================================================

func NewDebouncer(delay time.Duration, fn func()) *Debouncer {
	return &Debouncer{delay: delay, fn: fn}
}

func (d *Debouncer) Trigger() {
	d.mu.Lock()
	defer d.mu.Unlock()
	if d.stopped {
		return
	}
	d.pending = true
	if d.timer != nil {
		d.timer.Stop()
	}
	var timer *time.Timer
	timer = time.AfterFunc(d.delay, func() {
		d.mu.Lock()
		if d.timer != timer || !d.pending || d.stopped {
			d.mu.Unlock()
			return
		}
		d.pending = false
		d.timer = nil
		d.mu.Unlock()
		d.fn()
	})
	d.timer = timer
}

func (d *Debouncer) Cancel() {
	d.mu.Lock()
	defer d.mu.Unlock()
	d.pending = false
	if d.timer != nil {
		d.timer.Stop()
		d.timer = nil
	}
}

func (d *Debouncer) Flush() {
	d.mu.Lock()
	if !d.pending || d.stopped {
		d.mu.Unlock()
		return
	}
	d.pending = false
	if d.timer != nil {
		d.timer.Stop()
		d.timer = nil
	}
	d.mu.Unlock()
	d.fn()
}

func (d *Debouncer) Stop() {
	d.mu.Lock()
	d.stopped = true
	d.mu.Unlock()
	d.Cancel()
}

func NewThrottler(interval time.Duration, fn func()) *Throttler {
	return &Throttler{interval: interval, fn: fn}
}

func (t *Throttler) Trigger() {
	t.mu.Lock()
	now := time.Now()
	if !t.called || now.Sub(t.last) >= t.interval {
		t.called = true
		t.last = now
		t.mu.Unlock()
		t.fn()
		return
	}
	if t.timer == nil {
		wait := t.interval - now.Sub(t.last)
		t.timer = time.AfterFunc(wait, func() {
			t.mu.Lock()
			t.timer = nil
			t.last = time.Now()
			t.mu.Unlock()
			t.fn()
		})
	}
	t.mu.Unlock()
}

func NewBatcher[T any](delay time.Duration, max int, flush func([]T)) *Batcher[T] {
	return &Batcher[T]{delay: delay, max: max, flush: flush}
}

func (b *Batcher[T]) takeLocked() []T {
	items := b.items
	b.items = nil
	if b.timer != nil {
		b.timer.Stop()
		b.timer = nil
	}
	return items
}

func (b *Batcher[T]) Add(v T) {
	b.mu.Lock()
	if b.closed {
		b.mu.Unlock()
		return
	}
	b.items = append(b.items, v)
	if b.max > 0 && len(b.items) >= b.max {
		items := b.takeLocked()
		b.mu.Unlock()
		b.flush(items)
		return
	}
	if len(b.items) == 1 {
		var timer *time.Timer
		timer = time.AfterFunc(b.delay, func() {
			b.mu.Lock()
			if b.timer != timer {
				b.mu.Unlock()
				return
			}
			items := b.takeLocked()
			b.mu.Unlock()
			if len(items) > 0 {
				b.flush(items)
			}
		})
		b.timer = timer
	}
	b.mu.Unlock()
}

func (b *Batcher[T]) Close() {
	b.mu.Lock()
	b.closed = true
	items := b.takeLocked()
	b.mu.Unlock()
	if len(items) > 0 {
		b.flush(items)
	}
}
